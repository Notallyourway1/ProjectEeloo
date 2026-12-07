namespace ProjectEeloo
{
    // Per-save options, shown with the game's difficulty settings (pause menu, Settings, Difficulty
    // Options in flight; also when starting a new game).
    public sealed class EelooSettings : GameParameters.CustomParameterNode
    {
        public override string Title => "Warheads";
        public override string Section => "Project Eeloo";
        public override string DisplaySection => "Project Eeloo";
        public override int SectionOrder => 1;
        public override GameParameters.GameMode GameMode => GameParameters.GameMode.ANY;
        public override bool HasPresets => false;

        [GameParameters.CustomParameterUI("Blasts destroy craft", toolTip =
            "On: an Eeloo nuclear blast permanently destroys craft and kerbals within its damage radius, " +
            "including craft too far away to be loaded. Off: the blast is only looks and sound.")]
        public bool blastsDestroy = true;

        [GameParameters.CustomIntParameterUI("Damage radius (m)", minValue = (int)EelooConstants.DamageRadiusMinM,
            maxValue = (int)EelooConstants.DamageRadiusMaxM, stepSize = 250, toolTip =
            "How far from a blast craft are destroyed. Beyond about 2 km, bombing runs at the default height " +
            "and speed are held because the missile would be caught too.")]
        public int damageRadiusM = (int)EelooConstants.DamageRadiusM;

        private static EelooSettings Current => HighLogic.CurrentGame?.Parameters.CustomParams<EelooSettings>();

        // On unless switched off, also where there is no game to ask.
        public static bool BlastsDestroy => Current?.blastsDestroy ?? true;

        public static double DamageRadius =>
            EelooBlastRule.Radius(Current?.damageRadiusM ?? EelooConstants.DamageRadiusM);
    }
}
