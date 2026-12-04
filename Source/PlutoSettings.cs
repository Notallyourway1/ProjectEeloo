namespace ProjectPluto
{
    // Per-save options, shown with the game's difficulty settings (pause menu, Settings, Difficulty
    // Options in flight; also when starting a new game).
    public sealed class PlutoSettings : GameParameters.CustomParameterNode
    {
        public override string Title => "Warheads";
        public override string Section => "Project Pluto";
        public override string DisplaySection => "Project Pluto";
        public override int SectionOrder => 1;
        public override GameParameters.GameMode GameMode => GameParameters.GameMode.ANY;
        public override bool HasPresets => false;

        [GameParameters.CustomParameterUI("Blasts destroy craft", toolTip =
            "On: a Pluto nuclear blast permanently destroys craft and kerbals within its damage radius, " +
            "including craft too far away to be loaded. Off: the blast is only looks and sound.")]
        public bool blastsDestroy = true;

        // On unless switched off, also where there is no game to ask.
        public static bool BlastsDestroy =>
            HighLogic.CurrentGame?.Parameters.CustomParams<PlutoSettings>()?.blastsDestroy ?? true;
    }
}
