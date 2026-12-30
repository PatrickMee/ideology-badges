using HarmonyLib;
using Verse;

namespace IdeologyBadges
{
    [StaticConstructorOnStartup]
    internal static class IdeologyBadgesBootstrap
    {
        private const string HarmonyId = "patrickmee.ideologybadges";

        static IdeologyBadgesBootstrap()
        {
            new Harmony(HarmonyId).PatchAll(typeof(IdeologyBadgesBootstrap).Assembly);
        }
    }
}
