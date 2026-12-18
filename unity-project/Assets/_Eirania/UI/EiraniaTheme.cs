using Eirania.Core;
using UnityEngine;

namespace Eirania.UI
{
    /// <summary>
    /// WCAG 2.1 verified color palette mirrored from docs/02-design-system/eirania_color_tokens.json.
    /// Never place white text on SkyBlue (#3AA6E8, 2.69:1 FAIL); use DeepNavy (#1F2D4D, 5.06:1 AA)
    /// or pair white with SkyBlueDark (#1B75B0, 4.98:1 AA).
    /// </summary>
    public static class EiraniaTheme
    {
        public static readonly Color CreamCanvas = Hex(0xFFF9EF);
        public static readonly Color WarmCard = Hex(0xF8F1DE);
        public static readonly Color DeepNavy = Hex(0x1F2D4D);
        public static readonly Color MutedSlate = Hex(0x4A4F55);

        public static readonly Color SkyBlue = Hex(0x3AA6E8);
        public static readonly Color SkyBlueDark = Hex(0x1B75B0);
        public static readonly Color SunGold = Hex(0xFFB703);
        public static readonly Color HintGlow = Hex(0xFFE08A);
        public static readonly Color MeadowGreen = Hex(0x52B788);
        public static readonly Color ForestGround = Hex(0x7EC850);
        public static readonly Color ForestTree = Hex(0x3E8E5A);
        public static readonly Color ForestTrunk = Hex(0x8D5B4C);
        public static readonly Color CoralBerry = Hex(0xE87878);
        public static readonly Color BerryAccent = Hex(0xC73E5E);
        public static readonly Color ParentAlertRed = Hex(0xC24D3A);
        public static readonly Color LockedCard = Hex(0xDCE2E8);
        public static readonly Color PureWhite = Color.white;

        // Playful Storybook UI Candy Palette (WCAG AA >= 4.5:1 with DeepNavy #1F2D4D text)
        public static readonly Color SkyTop = Hex(0x63C5FA);
        public static readonly Color SkyMid = Hex(0xA6E4FF);
        public static readonly Color SkyHorizon = Hex(0xFFF6D9);
        public static readonly Color HillFar = Hex(0x7FD47B);
        public static readonly Color HillNear = Hex(0x52B862);
        public static readonly Color CardCream = Hex(0xFFFDF6);
        public static readonly Color CandySky = Hex(0x74CEFF);
        public static readonly Color CandyPeach = Hex(0xFFC26E);
        public static readonly Color CandyMint = Hex(0x7CE6AC);
        public static readonly Color CandyLavender = Hex(0xC9B6FF);
        public static readonly Color CandyPink = Hex(0xFFB3C6);
        public static readonly Color CandyLemon = Hex(0xFFE77A);

        public static Color Darken(Color c, float amount = 0.30f)
        {
            return new Color(
                Mathf.Lerp(c.r, 0.10f, amount),
                Mathf.Lerp(c.g, 0.15f, amount),
                Mathf.Lerp(c.b, 0.28f, amount),
                c.a);
        }

        // 4 V2 Indonesian Character Signature Colors
        public static readonly Color Boy01Vest = Hex(0x5AAAE3);
        public static readonly Color Boy01Pants = Hex(0x7A8948);
        public static readonly Color Boy02Koko = Hex(0x52B788);
        public static readonly Color Boy02Peci = Hex(0x1F2D4D);
        public static readonly Color Girl01Jacket = Hex(0xE87878);
        public static readonly Color Girl01Bow = Hex(0xF5C752);
        public static readonly Color Girl02Tunic = Hex(0x2F989B);
        public static readonly Color Girl02Bergo = Hex(0xF5C752);
        public static readonly Color SkinSawoMatang = Hex(0xD2996C);

        public static Color GetCharacterPrimaryColor(string characterId)
        {
            if (characterId == CharacterRoster.Boy01) return Boy01Vest;
            if (characterId == CharacterRoster.Boy02) return Boy02Koko;
            if (characterId == CharacterRoster.Girl01) return Girl01Jacket;
            return Girl02Tunic;
        }

        public static Color GetCharacterAccentColor(string characterId)
        {
            if (characterId == CharacterRoster.Boy01) return Boy01Pants;
            if (characterId == CharacterRoster.Boy02) return Boy02Peci;
            if (characterId == CharacterRoster.Girl01) return Girl01Bow;
            return Girl02Bergo;
        }

        public static Color Hex(uint rgb, float alpha = 1f)
        {
            float r = ((rgb >> 16) & 0xFF) / 255f;
            float g = ((rgb >> 8) & 0xFF) / 255f;
            float b = (rgb & 0xFF) / 255f;
            return new Color(r, g, b, alpha);
        }
    }
}
