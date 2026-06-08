namespace FootballLeague.Services
{
    /// <summary>
    /// Унифициран резултат от операция в Business Logic слоя.
    /// Forms-ите никога не хвърлят exceptions от Services —
    /// те проверяват ServiceResult.Success.
    /// </summary>
    public class ServiceResult
    {
        public bool          Success  { get; private set; }
        public string        Message  { get; private set; } = string.Empty;
        public List<string>  Errors   { get; private set; } = new();
        public object?       Data     { get; private set; }

        private ServiceResult() { }

        public static ServiceResult Ok(string message = "Операцията е успешна.", object? data = null)
            => new() { Success = true, Message = message, Data = data };

        public static ServiceResult Fail(string message)
            => new() { Success = false, Message = message, Errors = new() { message } };

        public static ServiceResult Fail(List<string> errors)
            => new() { Success = false, Message = errors.FirstOrDefault() ?? "Грешка.", Errors = errors };

        public static ServiceResult Fail(Exception ex)
            => new() { Success = false, Message = ex.Message, Errors = new() { ex.Message } };

        /// <summary>Показва грешките в MessageBox — удобен helper за Forms.</summary>
        public void ShowError(string title = "Грешка")
        {
            if (!Success)
                MessageBox.Show(string.Join("\n", Errors), title,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
