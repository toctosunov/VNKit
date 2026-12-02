using UnityEngine;
using UnityEngine.UI;

namespace VNKit
{
    /// <summary>
    /// Wires the AUTO/SKIP buttons VNPlayerSetup creates to VNPlayer.SetAutoPlay/SetSkip, and tints
    /// them each frame to reflect VNPlayer.autoPlay/skipEnabled. A separate tiny component rather
    /// than folding this into VNPlayer itself: it's pure UI chrome (plain Image tint, no Toggle
    /// component) with nothing else depending on it.
    /// </summary>
    [RequireComponent(typeof(VNPlayer))]
    public class VNAutoSkipButtons : MonoBehaviour
    {
        public VNPlayer player;
        public Image autoButton;
        public Image skipButton;
        public Color offColor = new Color(0.15f, 0.15f, 0.2f, 0.85f);
        public Color onColor = new Color(0.25f, 0.55f, 0.35f, 0.95f);

        void Reset() => player = GetComponent<VNPlayer>();

        void Awake()
        {
            if (player == null) player = GetComponent<VNPlayer>();

            var autoBtn = autoButton != null ? autoButton.GetComponent<Button>() : null;
            if (autoBtn != null) autoBtn.onClick.AddListener(() => player.SetAutoPlay(!player.autoPlay));

            var skipBtn = skipButton != null ? skipButton.GetComponent<Button>() : null;
            if (skipBtn != null) skipBtn.onClick.AddListener(() => player.SetSkip(!player.skipEnabled));
        }

        void Update()
        {
            if (player == null) return;
            if (autoButton != null) autoButton.color = player.autoPlay ? onColor : offColor;
            if (skipButton != null) skipButton.color = player.skipEnabled ? onColor : offColor;
        }
    }
}
