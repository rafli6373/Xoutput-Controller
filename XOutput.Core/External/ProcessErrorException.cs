using System;
using System.Diagnostics;

namespace XOutput.External
{
    public sealed class ProcessErrorException : Exception
    {
        public Process Process { get; private set; }

        public ProcessErrorException() { }

        public ProcessErrorException(string message) : base(message) { }

        public ProcessErrorException(string message, Exception innerException) : base(message, innerException) { }

        public ProcessErrorException(Process process) : this($"Process failed with exit code {process.ExitCode}")
        {
            Process = process;
        }
    }
}
