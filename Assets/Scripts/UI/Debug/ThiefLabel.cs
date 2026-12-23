using UnityEngine;

// F1: hırsızın üstünde etkin planını ve sıradaki adımı yazar (şartname §2.4, §4.5).
[RequireComponent(typeof(Thief))]
public class ThiefLabel : MonoBehaviour
{
    public StateLabel label;

    Thief thief;

    void Awake() => thief = GetComponent<Thief>();

    void LateUpdate() => label.Show(thief.DebugText, thief.Hiding ? Color.yellow : Color.white);
}
