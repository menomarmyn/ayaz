using TMPro;
using UnityEngine;

// Кнопка «FX: ON / OFF» в меню паузы — для видео «до / после»: тот же момент игры без эффектов и с ними.
// Меняем текст у ВСЕХ TextMeshPro внутри кнопки: у надписи есть ещё тень (Label_Shadow).
public class JuiceSwitch : MonoBehaviour
{
    void OnEnable()
    {
        Juice.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Juice.Changed -= Refresh;
    }

    public void Toggle()
    {
        Juice.Toggle();
    }

    void Refresh()
    {
        string text = Juice.On ? "FX: ON" : "FX: OFF";
        foreach (TextMeshProUGUI t in GetComponentsInChildren<TextMeshProUGUI>(true))
            t.text = text;
    }
}
