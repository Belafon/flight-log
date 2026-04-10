namespace FlightLogNet.Tests.Operation
{
    using System;

    using FlightLogNet.Operation;

    using Microsoft.Extensions.Configuration;

    using Xunit;

    public class GetExportToCsvOperationTests(GetExportToCsvOperation getExportToCsvOperation, IConfiguration configuration)
    {
        [Fact]
        public void Execute_StateUnderTest_ExpectedBehavior()
        {
            // Arrange
            TestDatabaseGenerator.DeleteOldDatabase(configuration);
            DateTime fixedDate = new DateTime(2020, 1, 2, 16, 57, 10, DateTimeKind.Local);
            TestDatabaseGenerator.CreateTestDatabaseWithFixedTime(fixedDate, configuration);
            var expectedCsv = ExpectedResult.export;

            // Act
            var result = getExportToCsvOperation.Execute();

            // Assert
            Assert.Equal(expectedCsv, result);
        }
    }
}
