using UnityEngine;

public class WebLink : MonoBehaviour
{
    [Header("Адрес ссылки")]
    public string websiteURL;
    public void OpenWebsite()
    {
        

        if (!string.IsNullOrWhiteSpace(websiteURL))
            Application.OpenURL(websiteURL);
    }
}
