using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Easter Egg theo GDD (mục 4.12): Nhập Konami Code (↑ ↑ ↓ ↓ ← → ← → B A)
/// để mở khóa hiệu ứng "Golden Armor" cho The Knight.
/// </summary>
public class KonamiCodeEasterEgg : MonoBehaviour
{
    public Color goldenArmorTint = new Color(1f, 0.86f, 0.25f, 1f);
    public bool isUnlocked { get; private set; }

    private static readonly Key[] Sequence =
    {
        Key.UpArrow, Key.UpArrow,
        Key.DownArrow, Key.DownArrow,
        Key.LeftArrow, Key.RightArrow,
        Key.LeftArrow, Key.RightArrow,
        Key.B, Key.A
    };

    private int _index;

    void Update()
    {
        if (isUnlocked || Keyboard.current == null) return;

        if (Keyboard.current[Sequence[_index]].wasPressedThisFrame)
        {
            _index++;
            if (_index >= Sequence.Length)
            {
                UnlockGoldenArmor();
            }
        }
        else if (Keyboard.current.anyKey.wasPressedThisFrame)
        {
            _index = Keyboard.current[Sequence[0]].wasPressedThisFrame ? 1 : 0;
        }
    }

    private void UnlockGoldenArmor()
    {
        isUnlocked = true;
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.color = goldenArmorTint;
        Debug.Log("<color=yellow>[Easter Egg] KONAMI CODE ACTIVATED — Golden Armor Unlocked!</color>");
    }
}
