namespace StudentGrowth
{
    /// <summary>
    /// 新游戏开场只播一次：主菜单点「新游戏」时 Request，卧室场景启动时 Consume。
    /// 读档、从客厅再进卧室都不会再播。
    /// </summary>
    public static class OpeningCutsceneState
    {
        private static bool pending;

        public static bool Pending => pending;
        public static string CampusName { get; private set; }
        internal static string SummerName { get; private set; }
        internal static void RequestSummer(string validatedName)
        {
            if (!CampusWeekIdentity.TryName(validatedName, out var name)) throw new System.ArgumentException(nameof(validatedName));
            Request(); SummerName = name;
        }
        public static void RequestCampusWeek(string validatedName)
        {
            if (!CampusWeekIdentity.TryName(validatedName, out var name)) throw new System.ArgumentException(nameof(validatedName));
            Request(); CampusName = name;
        }

        public static void Request()
        {
            CampusName = null; SummerName = null; pending = true;
        }

        public static bool Consume()
        {
            if (!pending)
            {
                return false;
            }

            pending = false;
            return true;
        }

        public static void Clear()
        {
            CampusName = null; SummerName = null; pending = false;
        }
    }
}
