using System.Collections;
using UnityEngine;

// Белая вспышка при попадании. Материал врага сделан из Shader Graph HitFlash:
// Lerp(цвет спрайта, белый, _FlashAmount). Скрипт двигает _FlashAmount 0 -> 1 -> 0.
// MaterialPropertyBlock меняет значение только у ЭТОГО рендерера: новый Material на каждый удар не создаётся.
[RequireComponent(typeof(SpriteRenderer))]
public class HitFlash : MonoBehaviour
{
    static readonly int FlashId = Shader.PropertyToID("_FlashAmount");

    SpriteRenderer sr;
    MaterialPropertyBlock block;
    bool hasShader;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        block = new MaterialPropertyBlock();
        hasShader = sr.sharedMaterial != null && sr.sharedMaterial.HasProperty(FlashId);
    }

    public void Flash()
    {
        if (!Juice.On || !isActiveAndEnabled)
            return;
        StopAllCoroutines();
        StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        JuiceSettings s = Juice.S;
        Set(1f);                                           // чисто белый
        yield return new WaitForSeconds(s.flashHold);      // во время hit stop держится дольше
        for (float a = 1f; a > 0f; a -= Time.deltaTime / s.flashFade)
        {
            Set(a);
            yield return null;
        }
        Set(0f);
    }

    void Set(float v)
    {
        if (hasShader)
        {
            sr.GetPropertyBlock(block);
            block.SetFloat(FlashId, v);
            sr.SetPropertyBlock(block);
        }
        else
        {
            // Запасной вариант, если граф ещё не создан: красный оттенок.
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), v);
        }
    }

    void OnDisable()
    {
        if (sr != null) Set(0f);
    }
}
