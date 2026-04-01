namespace SportsStore.Services.Commands
{
    public class CommandResult
    {
        private CommandResult(bool success, string message = null)
        {
            Success = success;
            Message = message;
        }

        public bool Success { get; }
        public string Message { get; }

        public static CommandResult Ok(string message = null) => new(true, message);
        public static CommandResult Fail(string message) => new(false, message);
    }
}
