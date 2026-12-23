using UnityEngine;

public class CenterReticleText : MonoBehaviour
{
    private GUIStyle style;

    private void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.normal.textColor = Color.black;
        }

        style.fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height / 40f));
        GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), "SA", style);
    }
}
