namespace GetOut.UI
{
    public sealed class InGameSettingsDialog
    {
        public string Token { get; set; }
        public bool IsDisplay { get; set; }
        public bool DisplayReady { get; set; }
        public bool CanConfirm { get; set; }
        public string RowId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string CancelLabel { get; set; }
        public string ConfirmLabel { get; set; }
        public string BeforeLabel { get; set; }
        public string AfterLabel { get; set; }
        public string FirstAction { get; set; }
        public string FirstBefore { get; set; }
        public string FirstAfter { get; set; }
        public string SecondAction { get; set; }
        public string SecondBefore { get; set; }
        public string SecondAfter { get; set; }
    }
}

