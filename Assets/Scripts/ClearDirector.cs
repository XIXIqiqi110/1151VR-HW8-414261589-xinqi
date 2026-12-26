using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 過關總結算控制器（相容 Unity 6000.2.14f1）：
/// 顯示本局評級 (S/A/B/C)、最高海拔、通關時間、跳躍次數、碎裂平台與突發事件統計，
/// 按一下滑鼠左鍵或 Space 返回 GameScene 再玩一次。
/// </summary>
public class ClearDirector : MonoBehaviour
{
    private string outcomeTitle;
    private float maxAlt;
    private float elapsedTime;
    private int jumps;
    private int hits;
    private int fragile;
    private int weather;
    private string rank;

    private Texture2D panelTex;
    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle hintStyle;

    void Start()
    {
        outcomeTitle = PlayerPrefs.GetString("ClimbCloud_Outcome", "月球 Boss 討伐成功！");
        maxAlt = PlayerPrefs.GetFloat("ClimbCloud_MaxAlt", 0f);
        elapsedTime = PlayerPrefs.GetFloat("ClimbCloud_Time", 0f);
        jumps = PlayerPrefs.GetInt("ClimbCloud_Jumps", 0);
        hits = PlayerPrefs.GetInt("ClimbCloud_Hits", 0);
        fragile = PlayerPrefs.GetInt("ClimbCloud_Fragile", 0);
        weather = PlayerPrefs.GetInt("ClimbCloud_Weather", 0);

        if (hits == 0 && elapsedTime <= 75f) rank = "S";
        else if (hits <= 2) rank = "A";
        else if (hits <= 5) rank = "B";
        else rank = "C";

        panelTex = new Texture2D(1, 1);
        panelTex.SetPixel(0, 0, Color.white);
        panelTex.Apply();
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
        {
            SceneManager.LoadScene("GameScene");
        }
    }

    void OnGUI()
    {
        if (panelTex == null) return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.font = ProceduralAudio.GetChineseFont(22);
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.normal.textColor = new Color(1f, 0.88f, 0.42f, 1f);

            bodyStyle = new GUIStyle(GUI.skin.label);
            bodyStyle.font = ProceduralAudio.GetChineseFont(16);
            bodyStyle.alignment = TextAnchor.MiddleCenter;
            bodyStyle.normal.textColor = Color.white;

            hintStyle = new GUIStyle(GUI.skin.label);
            hintStyle.font = ProceduralAudio.GetChineseFont(15);
            hintStyle.fontStyle = FontStyle.Bold;
            hintStyle.alignment = TextAnchor.MiddleCenter;
            hintStyle.normal.textColor = new Color(0.62f, 0.95f, 0.78f, 1f);
        }

        float w = 440f;
        float h = 260f;
        float x = (Screen.width - w) * 0.5f;
        float y = Screen.height * 0.48f;

        Color prev = GUI.color;
        GUI.color = new Color(0.05f, 0.08f, 0.18f, 0.88f);
        GUI.DrawTexture(new Rect(x, y, w, h), panelTex);
        GUI.color = prev;

        GUI.Label(new Rect(x, y + 16f, w, 34f), $"{outcomeTitle}  ·  評級 {rank}", titleStyle);

        string stats =
            $"最高海拔：{maxAlt:F1} m    |    通關時間：{elapsedTime:F1} 秒\n" +
            $"總跳躍次數：{jumps} 次    |    受擊次數：{hits} 次\n" +
            $"踩過消失雲/隕石：{fragile} 次    |    渡過突發事件：{weather} 次";

        GUI.Label(new Rect(x + 16f, y + 66f, w - 32f, 118f), stats, bodyStyle);
        GUI.Label(new Rect(x, y + 206f, w, 32f), "按一下畫面 或 按下 Space 鍵再玩一次", hintStyle);
    }
}
