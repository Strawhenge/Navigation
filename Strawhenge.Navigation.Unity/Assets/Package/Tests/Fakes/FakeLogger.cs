using NUnit.Framework;
using Strawhenge.Common.Logging;
using System;
using System.Collections.Generic;

namespace Strawhenge.Navigation.Unity.Tests.Fakes
{
    // Writes every message to the test output and records it, so tests can assert on what was logged.
    // Errors and exceptions fail the test, as Unity's test runner does for an unexpected Debug.LogError, unless
    // it's made with expectErrors (for tests of an error being logged): then errors are recorded in Errors.
    class FakeLogger : ILogger
    {
        readonly List<string> _messages = new();
        readonly List<string> _warnings = new();
        readonly List<string> _errors = new();
        readonly bool _expectErrors;

        public FakeLogger(bool expectErrors = false)
        {
            _expectErrors = expectErrors;
        }

        // Everything logged, at any level.
        public IReadOnlyList<string> Messages => _messages;

        public IReadOnlyList<string> Warnings => _warnings;

        public IReadOnlyList<string> Errors => _errors;

        public bool IsEnabled(LogLevel level) => true;

        public void LogInformation(string message)
        {
            Record("Information", message);
        }

        public void LogWarning(string message)
        {
            Record("Warning", message);
            _warnings.Add(message);
        }

        public void LogError(string message)
        {
            Record("Error", message);
            _errors.Add(message);

            if (!_expectErrors)
                Assert.Fail($"Unexpected error logged: {message}");
        }

        public void LogException(Exception exception)
        {
            Record("Exception", exception.ToString());
            Assert.Fail($"Unexpected exception logged: {exception}");
        }

        void Record(string level, string message)
        {
            _messages.Add(message);
            TestContext.WriteLine($"[{level}] {message}");
        }
    }
}