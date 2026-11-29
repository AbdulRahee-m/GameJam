using UnityEngine;

namespace ExamPanic.Gameplay
{
    public enum PlayerAvatarGender
    {
        Boy = 0,
        Girl = 1
    }

    /// <summary>
    /// Stores and persists the player's chosen Student Name and Boy/Girl Avatar across
    /// Start Menu, Dialogue nameplates/portraits, Seating Chart, Exam Paper, Report Card, and Easter eggs.
    /// </summary>
    public static class PlayerProfileManager
    {
        private const string PrefKeyName = "ExamPanic_PlayerName";
        private const string PrefKeyGender = "ExamPanic_PlayerGender";
        public const string DefaultPlayerName = "Jordan";

        private static string cachedName;
        private static int cachedGender = -1;

        public static string PlayerName
        {
            get
            {
                if (cachedName == null)
                    cachedName = SanitizeName(PlayerPrefs.GetString(PrefKeyName, DefaultPlayerName));
                return cachedName;
            }
        }

        public static string DisplayNameUpper => PlayerName.ToUpperInvariant();

        public static PlayerAvatarGender AvatarGender
        {
            get
            {
                if (cachedGender < 0)
                    cachedGender = PlayerPrefs.GetInt(PrefKeyGender, 0) == 1 ? 1 : 0;
                return (PlayerAvatarGender)cachedGender;
            }
        }

        public static bool IsGirl => AvatarGender == PlayerAvatarGender.Girl;

        public static string PlayerPortraitResourcePath =>
            IsGirl ? "UI/Portraits/Portrait_Player_Girl" : "UI/Portraits/Portrait_Player_Boy";

        public static void SetProfile(string rawName, PlayerAvatarGender gender)
        {
            cachedName = SanitizeName(rawName);
            cachedGender = (int)gender;
            PlayerPrefs.SetString(PrefKeyName, cachedName);
            PlayerPrefs.SetInt(PrefKeyGender, cachedGender);
            PlayerPrefs.Save();

            // Sync active student roster seat label immediately if loaded
            if (StudentRegistry.Instance != null)
            {
                foreach (var sp in StudentRegistry.Instance.Roster)
                {
                    if (sp.IsPlayerSeat)
                        sp.Name = cachedName;
                }
            }
        }

        public static void SetName(string rawName) => SetProfile(rawName, AvatarGender);

        public static void SetGender(PlayerAvatarGender gender) => SetProfile(PlayerName, gender);

        public static string SanitizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return DefaultPlayerName;
            string s = raw.Trim();
            if (s.Length > 16) s = s.Substring(0, 16).Trim();
            return string.IsNullOrEmpty(s) ? DefaultPlayerName : s;
        }

        public static bool IsPlayerSpeaker(string rawSpeaker)
        {
            if (string.IsNullOrWhiteSpace(rawSpeaker)) return true;
            string up = rawSpeaker.Trim().ToUpperInvariant();
            if (up == "YOU" || up == "PLAYER" || up == "ME" || up == "STUDENT") return true;
            return up == DisplayNameUpper;
        }

        public static string ResolveSpeakerName(string rawSpeaker)
        {
            if (IsPlayerSpeaker(rawSpeaker)) return DisplayNameUpper;
            return rawSpeaker;
        }
    }
}
