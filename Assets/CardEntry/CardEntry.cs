using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

[RequireComponent(typeof(StationAudio))]
public sealed class CardEntry : MonoBehaviour
{
    enum Phase { Waiting, Starting, EnterCode, Welcome }

    [Header("Code Form Canvas")]
    [SerializeField] CanvasGroup terminal;
    [SerializeField] RectTransform safeFrame;
    [SerializeField] CanvasGroup prompt;
    [SerializeField] InputField field;
    [SerializeField] Button submit;
    [SerializeField] GameObject error, welcome;
    [Header("Финал с промокодом")]
    [SerializeField] TextPhysicsScatter percentageScatter;
    [SerializeField] TMP_Text promoIntro, promoOffer, promoCode;
    [SerializeField, Min(0)] float promoIntroHold = 2.2f;
    string redeemedCode;
    [SerializeField] TextAsset acceptedCodes;
    [SerializeField] Camera sceneCamera;
    [SerializeField] Transform cartridge, rest, slot, glass;
    [SerializeField] MeshCollider cartridgeSurface;
    [SerializeField] MeshRenderer rim, screen;
    [SerializeField] Light screenSpill;
    [SerializeField, Min(1)] float phosphorBrightness = 2.2f;
    [SerializeField, Min(0)] float spillBrightness = 2.4f;
    [SerializeField] Material sparkMaterial;
    ParticleSystem sparks;
    StationAudio sound;
    bool wasHovered;
    const float ApproachDuration = 1.95f;
    const float LiftStart = ApproachDuration + .294f;
    const float DropStart = LiftStart + .23f;
    const float ImpactTime = DropStart + .14f;
    const float PowerDelay = 2f;
    const float SignalFade = 1.9f;
    const float PromptStart = SignalFade + 1f;
    const float ZoomStart = PromptStart + 1.25f;
    readonly HashSet<string> codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    MaterialPropertyBlock rimProperties;
    MaterialPropertyBlock screenProperties;
    static readonly int Intensity = Shader.PropertyToID("_Intensity");
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    Phase phase;
    Vector3 flightStart;
    Vector3 startScale;
    Quaternion flightRotation;
    Quaternion cameraRestRotation;
    float highlight;
    float landedAt;
    float elapsed, zoom;


    void OnEnable()
    {
        cameraRestRotation = sceneCamera.transform.rotation;
        sound = GetComponent<StationAudio>();
        wasHovered = false;
        rimProperties = new MaterialPropertyBlock();
        screenProperties = new MaterialPropertyBlock();
        submit.onClick.AddListener(AcceptCode);
        field.onSubmit.AddListener(OnCodeSubmitted);
        codes.Clear();
        foreach (string line in acceptedCodes.text.Split('\n'))
            if (!string.IsNullOrWhiteSpace(line)) codes.Add(line.Trim());
        startScale = rest.localScale;
        terminal.alpha = 0;
        terminal.interactable = terminal.blocksRaycasts = false;
        prompt.gameObject.SetActive(true);
        prompt.alpha = 1;
        field.gameObject.SetActive(true);
        submit.gameObject.SetActive(true);
        error.SetActive(false);
        welcome.SetActive(false);
        redeemedCode = null;
        promoIntro.gameObject.SetActive(false);
        promoOffer.gameObject.SetActive(false);
        promoCode.gameObject.SetActive(false);
        percentageScatter.Completed += ShowPromo;
        field.SetTextWithoutNotify("");
        phase = Phase.Waiting;
        highlight = 0;
        landedAt = -1;
        zoom = elapsed = 0;
        rim.enabled = true;
        screen.enabled = true;
        SetSignal(0);
        FloatCartridge();
        FrameCamera();
    }

    void Update()
    {
        if (phase == Phase.Waiting)
        {
            elapsed += Time.unscaledDeltaTime;
            FloatCartridge();
            bool touch = Input.touchCount > 0;
            Vector2 point = touch ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            bool pressed = touch ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
            UpdatePointer(point, touch || Input.mousePresent, pressed);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) Launch();
        }
        else if (phase == Phase.Starting) AnimateStart();
        FrameCamera();
        if (terminal.alpha > 0) FitControls();
    }

    void FloatCartridge()
    {
        float cycle = elapsed * (2 * Mathf.PI / 7.6f);
        float sway = Mathf.Sin(2 * cycle);
        cartridge.position = rest.position + rest.rotation * new Vector3(
            -.027f * sway, .047f * Mathf.Sin(cycle), .024f * Mathf.Sin(cycle * 2 + .4f));
        cartridge.rotation = rest.rotation * Quaternion.Euler(
            2f * Mathf.Sin(cycle - .4f), -1.35f * Mathf.Sin(2 * cycle + .3f), 2.45f * sway);
        cartridge.localScale = startScale;
    }

    void UpdatePointer(Vector2 point, bool present, bool pressed)
    {
        bool over = present && cartridgeSurface.Raycast(
            sceneCamera.ScreenPointToRay(point), out _, sceneCamera.farClipPlane);
        if (over && !wasHovered && !pressed) sound.Hover();
        wasHovered = over;
        highlight = Mathf.MoveTowards(highlight, over ? 1 : 0, Time.unscaledDeltaTime * 6);
        rimProperties.SetFloat(Intensity, Mathf.Lerp(1.35f, 6f, highlight));
        rim.SetPropertyBlock(rimProperties);
        if (over && pressed) Launch();
    }
    void Launch()
    {
        if (phase != Phase.Waiting) return;
        phase = Phase.Starting;
        elapsed = 0;
        flightStart = cartridge.position;
        flightRotation = cartridge.rotation;
        sound.Press();
        rim.enabled = false;
        Burst(cartridgeSurface.bounds, false);
    }

    void Burst(Bounds bounds, bool impact)
    {
        if (!sparks)
        {
            var source = new GameObject("Cartridge sparks");
            source.transform.SetParent(transform, false);
            sparks = source.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            source.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMaterial;
        }
        sparks.transform.position = bounds.center;
        sparks.Play();
        for (int i = 0; i < 28; i++)
        {
            float angle = (i + UnityEngine.Random.value) * (2 * Mathf.PI / 28);
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), -.22f);
            var spark = new ParticleSystem.EmitParams
            {
                position = bounds.center + Vector3.Scale(direction, bounds.extents),
                velocity = (impact ? new Vector3(direction.x, .28f + Mathf.Abs(direction.y), -.4f) : direction)
                    * UnityEngine.Random.Range(.65f, 1.75f),
                startSize = UnityEngine.Random.Range(.028f, .075f),
                startLifetime = UnityEngine.Random.Range(.3f, .62f),
                startColor = Color.Lerp(new Color(.54f, .15f, 1), new Color(.92f, .53f, 1), UnityEngine.Random.value)
            };
            sparks.Emit(spark, 1);
        }
    }

    void AnimateStart()
    {
        float previous = elapsed;
        elapsed += Time.unscaledDeltaTime;
        if (landedAt < 0)
        {
            const float flightSoundStart = .12f;
            if (previous < flightSoundStart && elapsed >= flightSoundStart) sound.BeginFlight();
            if (previous < ApproachDuration && elapsed >= ApproachDuration) sound.EndFlight();
            float t = Mathf.SmoothStep(0, 1, elapsed / ApproachDuration);
            Vector3 above = slot.position + Vector3.up * .50f;
            Vector3 bend = new Vector3(flightStart.x, above.y + .68f, flightStart.z);
            cartridge.position = Vector3.Lerp(Vector3.Lerp(flightStart, bend, t), Vector3.Lerp(bend, above, t), t);
            cartridge.localScale = Vector3.Lerp(startScale, Vector3.one, t);
            cartridge.rotation = Quaternion.Slerp(flightRotation, slot.rotation, t) * Quaternion.Euler(0, 360 * t, 0);
            if (elapsed >= LiftStart)
            {
                float lift = Mathf.SmoothStep(0, .105f, Mathf.InverseLerp(LiftStart, DropStart, elapsed));
                float drop = Mathf.InverseLerp(DropStart, ImpactTime, elapsed);
                cartridge.position = Vector3.Lerp(above + Vector3.up * lift, slot.position, drop * drop);
            }
            if (elapsed < ImpactTime) return;
            landedAt = elapsed;
            sound.Dock();
            // Emit along the lower edge where the cartridge meets the slot.
            Bounds body = cartridgeSurface.GetComponent<MeshRenderer>().bounds;
            Burst(new Bounds(new Vector3(body.center.x, body.min.y + .095f, body.min.z),
                new Vector3(body.size.x * .94f, .035f, .035f)), true);
        }
        float bootTime = elapsed - landedAt - PowerDelay;
        if (bootTime < 0) return;
        if (previous - landedAt - PowerDelay < 0) sound.PowerOn();
        SetSignal(Mathf.SmoothStep(0, 1, bootTime / SignalFade));
        if (bootTime < PromptStart) return;
        float promptAge = bootTime - PromptStart;
        terminal.alpha = Mathf.SmoothStep(0, 1, promptAge / .45f);
        if (terminal.alpha >= 1f) screen.enabled = false;
        float blink = Mathf.InverseLerp(.32f, .52f, promptAge);
        prompt.alpha = 1 - .63f * Mathf.Pow(Mathf.Sin(Mathf.PI * blink), 2);
        if (previous - landedAt - PowerDelay < ZoomStart && bootTime >= ZoomStart) sound.CameraApproach();
        zoom = Mathf.SmoothStep(0, 1, (bootTime - ZoomStart) / 1.55f);
        if (zoom >= 1)
        {
            phase = Phase.EnterCode;
            terminal.interactable = terminal.blocksRaycasts = true;
            if (!TouchScreenKeyboard.isSupported) field.ActivateInputField();
        }
    }

    void SetSignal(float light)
    {
        float emission = light * phosphorBrightness;
        screenProperties.SetVector(BaseColor, new Vector4(emission, emission, emission, 1));
        screen.SetPropertyBlock(screenProperties);
        screenSpill.intensity = light * spillBrightness;
        screenSpill.enabled = light > 0;
    }

    float CloseFraming => Mathf.Min(.66f, .95f / sceneCamera.aspect);

    void FrameCamera()
    {
        float aspect = sceneCamera.aspect;
        float rise = phase == Phase.Starting ? Mathf.SmoothStep(0, 1, elapsed / ApproachDuration) : 0;
        float boot = landedAt < 0 ? 0 : Mathf.SmoothStep(0, 1, (elapsed - landedAt - PowerDelay) / SignalFade);
        float wide = Mathf.Max(2.48f, 1.90f / aspect) * (1 + .13f * rise);
        wide *= Mathf.Lerp(1, .94f, boot);
        sceneCamera.orthographicSize = Mathf.Exp(Mathf.Lerp(Mathf.Log(wide), Mathf.Log(CloseFraming), zoom));
        Vector3 target = Vector3.Lerp(new Vector3(0, 1.77f - .05f * boot, 0), glass.position, zoom);
        Vector3 position = target - cameraRestRotation * Vector3.forward * 10;
        sceneCamera.transform.SetPositionAndRotation(position,
            cameraRestRotation * Quaternion.Euler(DockingPitch(), 0, 0));
    }

    float DockingPitch()
    {
        if (phase != Phase.Starting) return 0;
        const float trackingPitch = -2.4f;
        const float liftPitch = trackingPitch - .85f;
        const float impactPitch = 1.4f;
        if (elapsed < LiftStart)
            return Mathf.SmoothStep(0, trackingPitch, elapsed / ApproachDuration);
        if (elapsed < DropStart)
            return Mathf.SmoothStep(trackingPitch, liftPitch, Mathf.InverseLerp(LiftStart, DropStart, elapsed));
        if (landedAt < 0)
            return Mathf.SmoothStep(liftPitch, impactPitch, Mathf.InverseLerp(DropStart, ImpactTime, elapsed));
        return Mathf.SmoothStep(impactPitch, 0, (elapsed - landedAt) / .34f);
    }

    // Fit only the outer frame. The controls inside keep their authored RectTransforms.
    void FitControls()
    {
        Rect safe = Screen.safeArea;
        if (safe.width < 1 || safe.height < 1) safe = new Rect(0, 0, Screen.width, Screen.height);
        float panelScale = 1.30f * Mathf.Clamp(Mathf.Min(safe.width / 380f, safe.height / 340f), .12f, 2.2f);
        if (phase == Phase.EnterCode && TouchScreenKeyboard.visible)
            safe.yMin = Mathf.Clamp(TouchScreenKeyboard.area.yMax, safe.yMin, safe.yMax - 1);

        var canvasRect = (RectTransform)safeFrame.parent;
        Vector2 min = Vector2.Max(canvasRect.rect.min, FinalScreenPointOnCanvas(safe.min, canvasRect));
        Vector2 max = Vector2.Min(canvasRect.rect.max, FinalScreenPointOnCanvas(safe.max, canvasRect));
        Vector2 available = max - min;
        if (available.x <= 0 || available.y <= 0) return;

        float pixelWorldSize = 2 * CloseFraming / sceneCamera.pixelHeight;
        float scale = panelScale * pixelWorldSize / canvasRect.TransformVector(Vector3.right).magnitude;
        scale = Mathf.Min(scale, .9f * available.x / safeFrame.rect.width, available.y / safeFrame.rect.height);
        safeFrame.localScale = Vector3.one * scale;
        safeFrame.anchoredPosition = (min + max) * .5f;
    }

    Vector2 FinalScreenPointOnCanvas(Vector2 pixel, RectTransform canvasRect)
    {
        // Use the final camera framing throughout the approach so the layout zooms with the glass.
        Vector2 offset = (pixel - sceneCamera.pixelRect.center) * (2 * CloseFraming / sceneCamera.pixelHeight);
        Vector3 origin = glass.position + cameraRestRotation * new Vector3(offset.x, offset.y, -10);
        var ray = new Ray(origin, cameraRestRotation * Vector3.forward);
        var plane = new Plane(canvasRect.forward, canvasRect.position);
        plane.Raycast(ray, out float distance);
        return canvasRect.InverseTransformPoint(ray.GetPoint(distance));
    }

    void OnCodeSubmitted(string value) => AcceptCode();
    void AcceptCode()
    {
        if (phase != Phase.EnterCode) return;
        if (!codes.Contains(field.text.Trim()))
        {
            sound.CodeRejected();
            error.SetActive(true);
            field.ActivateInputField();
            return;
        }
        phase = Phase.Welcome;
        redeemedCode = field.text.Trim();
        sound.CodeAccepted();
        field.DeactivateInputField();
        field.gameObject.SetActive(false);
        submit.gameObject.SetActive(false);
        prompt.gameObject.SetActive(false);
        error.SetActive(false);
        welcome.SetActive(true);
    }

    void ShowPromo()
    {
        if (phase != Phase.Welcome || redeemedCode == null) return;
        welcome.SetActive(false);
        promoCode.text = redeemedCode;
        StartCoroutine(RevealPromo());
    }

    IEnumerator RevealPromo()
    {
        yield return AnimatePromoText(promoIntro, .45f, true);
        yield return new WaitForSecondsRealtime(promoIntroHold);
        yield return AnimatePromoText(promoIntro, .18f, false);
        yield return AnimatePromoText(promoOffer, .35f, true);
        yield return AnimatePromoText(promoCode, .45f, true);
    }

    // Open from a thin horizontal scanline and settle at the size authored on the Canvas.
    IEnumerator AnimatePromoText(TMP_Text label, float duration, bool opening)
    {
        RectTransform rect = label.rectTransform;
        Vector3 fullSize = rect.localScale;
        label.gameObject.SetActive(true);
        for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, time / duration);
            float amount = opening ? t : 1 - t;
            rect.localScale = Vector3.Scale(fullSize, new Vector3(1, Mathf.Lerp(.04f, 1, amount), 1));
            label.canvasRenderer.SetAlpha(amount);
            yield return null;
        }
        rect.localScale = fullSize;
        label.canvasRenderer.SetAlpha(1);
        label.gameObject.SetActive(opening);
    }

    void OnDisable()
    {
        if (percentageScatter) percentageScatter.Completed -= ShowPromo;
        StopAllCoroutines();
        if (sceneCamera) sceneCamera.transform.rotation = cameraRestRotation;
        if (submit) submit.onClick.RemoveListener(AcceptCode);
        if (field) field.onSubmit.RemoveListener(OnCodeSubmitted);

    }
}
