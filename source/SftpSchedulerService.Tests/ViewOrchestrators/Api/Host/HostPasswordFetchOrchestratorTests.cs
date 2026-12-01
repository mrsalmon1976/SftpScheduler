using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using NSubstitute;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Models;
using SftpScheduler.BLL.Repositories;
using SftpScheduler.BLL.Security;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Utilities;
using SftpSchedulerService.ViewOrchestrators.Api.Host;

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.Host
{
    [TestFixture]
    public class HostPasswordFetchOrchestratorTests
    {
        [Test]
        public void Execute_FetchesEntityAndReturnsDecryptedPassword()
        {
            IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
            IDbContext dbContext = Substitute.For<IDbContext>();
            dbContextFactory.GetDefaultDbContext().Returns(dbContext);

            int hostId = Faker.RandomNumber.Next(10, 1000);
            string hashId = UrlUtils.Encode(hostId);
            string encryptedPassword = Guid.NewGuid().ToString();
            string decryptedPassword = Guid.NewGuid().ToString();

            HostRepository hostRepo = Substitute.For<HostRepository>();
            var hostEntity = new SubstituteBuilder<HostEntity>().WithRandomProperties()
                .WithProperty(x => x.Id, hostId)
                .WithProperty(x => x.Password, encryptedPassword)
                .Build();
            hostRepo.GetByIdAsync(dbContext, hostId).Returns(hostEntity);

            IEncryptionProvider encryptionProvider = Substitute.For<IEncryptionProvider>();
            encryptionProvider.Decrypt(encryptedPassword).Returns(decryptedPassword);

            // execute
            var orchestrator = new HostPasswordFetchOrchestrator(Substitute.For<ILogger<HostPasswordFetchOrchestrator>>(), dbContextFactory, hostRepo, encryptionProvider);
            var result = orchestrator.Execute(hashId, "admin").Result as OkObjectResult;

            // assert
            Assert.That(result, Is.Not.Null);
            var password = result.Value!.GetType().GetProperty("password")!.GetValue(result.Value) as string;
            Assert.That(password, Is.EqualTo(decryptedPassword));
            encryptionProvider.Received(1).Decrypt(encryptedPassword);
        }

    }

}
