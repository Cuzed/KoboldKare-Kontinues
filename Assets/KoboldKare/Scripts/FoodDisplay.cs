using System;
using System.Collections;
using System.Collections.Generic;
using Naelstrof.Inflatable;
using UnityEngine;

public class FoodDisplay : MonoBehaviour {
    [SerializeField]
    private Inflatable sizeInflater;

    private GenericReagentContainer container;

    // KoboldKare Kontinues: the food model (cake in a bucket etc.) has a fixed size that depends on how big the
    // container is, not on how full it is. Vessels hold 5x more than in the original game, so growing with the
    // fill level made it huge. A bucket (100) shows it at the smallest size it used to have; bigger containers
    // a bit bigger, growing with the cube root of the capacity up to that of a 300-unit vessel (the trough).
    private const float bucketSize = 0.82f;
    private const float bucketCapacity = 100f;
    private const float largestShownCapacity = 300f;
    private float shownSize = -1f;

    private void OnEnable() {
        container = GetComponentInParent<GenericReagentContainer>();
        sizeInflater.OnEnable();
        shownSize = -1f;
        container.OnChange += OnReagentsChanged;
        OnReagentsChanged(container.GetContents(), GenericReagentContainer.InjectType.Inject);
    }

    private void OnDisable() {
        container.OnChange -= OnReagentsChanged;
    }

    void OnReagentsChanged(ReagentContents contents, GenericReagentContainer.InjectType injectType) {
        float capacity = Mathf.Clamp(container.maxVolume, 1f, largestShownCapacity);
        float size = bucketSize * Mathf.Pow(capacity / bucketCapacity, 1f / 3f);
        // Only when the container's capacity changes (e.g. on load), so it doesn't bounce on every pour.
        if (Mathf.Abs(size - shownSize) < 0.001f) {
            return;
        }
        shownSize = size;
        sizeInflater.SetSize(size, this);
    }
}
