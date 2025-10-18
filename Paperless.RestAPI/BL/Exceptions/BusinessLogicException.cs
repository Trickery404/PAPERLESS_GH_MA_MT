namespace Paperless.RestAPI.BL.Exceptions
{
    public class BusinessLogicException : Exception
    {
        public BusinessLogicException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
