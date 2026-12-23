using UnityEngine;

namespace Windrunner.Production
{
    [DisallowMultipleComponent]
    public sealed class ThiefAppearance : MonoBehaviour
    {
        public enum Outfit { HoodDown, HoodUp, Unclothed }

        [SerializeField] Outfit outfit;
        [SerializeField] GameObject[] clothing;
        [SerializeField] GameObject body, fullHair, hoodHair, hoodDown, hoodUp;

        public Outfit Current => outfit;

        void Awake() => SetOutfit(outfit);

        // These parameterless methods also work with UnityEvents and Timeline signal receivers.
        public void ShowHoodDown() => SetOutfit(Outfit.HoodDown);
        public void ShowHoodUp() => SetOutfit(Outfit.HoodUp);
        public void ShowUnclothed() => SetOutfit(Outfit.Unclothed);

        public void SetOutfit(Outfit value)
        {
            if ((uint)value > (uint)Outfit.Unclothed)
                throw new System.ArgumentOutOfRangeException(nameof(value));

            outfit = value;
            bool dressed = value != Outfit.Unclothed;
            bool hooded = value == Outfit.HoodUp;
            foreach (var piece in clothing) piece.SetActive(dressed);
            body.SetActive(!dressed);
            fullHair.SetActive(!hooded);
            hoodHair.SetActive(hooded);
            hoodDown.SetActive(value == Outfit.HoodDown);
            hoodUp.SetActive(hooded);
        }
    }
}
