using System;

namespace ResuMatch.Application.Exceptions
{
    public class DailyLimitExceededException : Exception
    {
        public DailyLimitExceededException(string message) : base(message)
        {
        }
    }
}
