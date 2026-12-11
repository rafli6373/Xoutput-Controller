using System;

namespace XOutput.DependencyInjection
{
    public sealed class NoValueFoundException : Exception
    {
        public NoValueFoundException() { }

        public NoValueFoundException(string message) : base(message) { }

        public NoValueFoundException(string message, Exception innerException) : base(message, innerException) { }

        public NoValueFoundException(Type type) : this($"No value found for {type.FullName}") { }
    }
}
