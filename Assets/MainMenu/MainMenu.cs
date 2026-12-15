using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] Font menuFont;
    GameObject modal;
    Text description;
    RectTransform actions;

    void Awake()
    {
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioListener.volume = PlayerPrefs.GetFloat("ActMasterVolume", 1f);
    }

    public void Play()
    {
        if (!modal) SceneManager.LoadScene("ActScene");
    }

    public void Quit()
    {
        if (modal) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    RectTransform Box(Transform parent, string label, Vector2 size, float y, Color color)
    {
        var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = new Vector2(0, y);
        return image.rectTransform;
    }

    Text Label(Transform parent, string value, int size)
    {
        var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;
        text.font = menuFont;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }

    void ActionButton(string label, float x, UnityEngine.Events.UnityAction action)
    {
        var rect = Box(actions, label, new Vector2(116, 48), 0, new Color(.47f,.26f,.09f));
        rect.anchoredPosition = new Vector2(x, 0);
        Label(rect, label, 19);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(action);
    }

    void Open(string title)
    {
        var shade = Box(transform, title, Vector2.zero, 0, new Color(0,0,0,.74f));
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        modal = shade.gameObject;
        var panel = Box(shade, "Panel", new Vector2(480,280), 0, new Color(.12f,.075f,.05f));
        Label(Box(panel,"Heading",new Vector2(440,60),86,Color.clear),title,32).color = new Color(1,.77f,.42f);
        description = Label(Box(panel,"Details",new Vector2(440,90),12,Color.clear),"",22);
        actions = Box(panel,"Actions",new Vector2(420,48),-84,Color.clear);
        ActionButton("Back", 0, Close);
    }

    void Close() => Destroy(modal);

    public void Credits()
    {
        if (modal) return;
        Open("Credits");
        description.text = "TOP GAME\nAct One Team";
    }

    public void Settings()
    {
        if (modal) return;
        Open("Settings");
        ActionButton("-", -138, () => Volume(-.1f));
        ActionButton("+", 138, () => Volume(.1f));
        Volume(0);
    }

    void Volume(float change)
    {
        AudioListener.volume = Mathf.Clamp01(AudioListener.volume + change);
        description.text = $"Volume   {Mathf.RoundToInt(AudioListener.volume * 100)}%";
        PlayerPrefs.SetFloat("ActMasterVolume", AudioListener.volume);
    }

    void Update()
    {
        if (modal && Input.GetKeyDown(KeyCode.Escape)) Close();
    }
}
