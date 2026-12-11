using System;
using System.Collections.Generic;

namespace XOutput.DependencyInjection
{
    public sealed class MultipleValuesFoundException : Exception
    {
        private readonly List<Resolver> resolvers;
        public List<Resolver> Resolvers => resolvers;
        private MultipleValuesFoundException() { }

        private MultipleValuesFoundException(string message) : base(message) { }

        private MultipleValuesFoundException(string message, Exception innerException) : base(message, innerException) { }

        public MultipleValuesFoundException(Type type, List<Resolver> resolvers) : this($"Multiple values found for {type.FullName}")
        {
            this.resolvers = resolvers;
        }
    }
}
