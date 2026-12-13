using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoneyFloater : MonoBehaviour {
    [SerializeField]
    private TMPro.TMP_Text text;
    private int nextUpdate;
    private const float fadeDistance = 5f;
    public void SetBounds(Bounds target) {
        transform.position = target.center;
        transform.localScale = Vector3.one * target.size.magnitude;
    }
    public void SetText(string newText) {
        SetText(newText, null);
    }

    // KoboldKare Kontinues: a name above the price. The text box is made for short prices and shrinks the font until
    // everything fits, which made names tiny and wrapped them; with a name it gets a wider, taller box without
    // wrapping, and the name a smaller line of its own.
    private Vector2? priceOnlySize;
    public void SetText(string newText, string label) {
        priceOnlySize ??= text.rectTransform.sizeDelta;
        bool hasLabel = !string.IsNullOrEmpty(label);
        text.rectTransform.sizeDelta = hasLabel ? priceOnlySize.Value * 2f : priceOnlySize.Value;
        text.enableWordWrapping = !hasLabel;
        text.text = hasLabel ? $"<size=60%>{label}</size>\n{newText}" : newText;
    }
    void OnEnable() {
        nextUpdate = 64;
        StartCoroutine(UpdateRoutine());
    }
    IEnumerator UpdateRoutine() {
        while (isActiveAndEnabled) {
            // Every few frames we update
            for (int i = 0; i < nextUpdate; i++) {
                yield return null;
            }

            float distance = Vector3.Distance(transform.position, OrbitCamera.GetPlayerIntendedPosition());
            transform.LookAt(OrbitCamera.GetPlayerIntendedPosition(), Vector3.up);
            text.alpha = Mathf.Clamp01(fadeDistance - distance);
            nextUpdate = distance < fadeDistance + 1f ? 1 : 64;
        }
    }
}
