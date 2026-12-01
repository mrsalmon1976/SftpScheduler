using Microsoft.AspNetCore.Mvc;
using SftpScheduler.BLL.Data;
using SftpScheduler.BLL.Repositories;
using SftpScheduler.BLL.Security;
using SftpSchedulerService.Utilities;

namespace SftpSchedulerService.ViewOrchestrators.Api.Host
{
    public interface IHostPasswordFetchOrchestrator : IViewOrchestrator
    {
        Task<IActionResult> Execute(string hash, string userName);
    }

    public class HostPasswordFetchOrchestrator : IHostPasswordFetchOrchestrator
    {
        private readonly ILogger<HostPasswordFetchOrchestrator> _logger;
        private readonly IDbContextFactory _dbContextFactory;
        private readonly HostRepository _hostRepository;
        private readonly IEncryptionProvider _encryptionProvider;

        public HostPasswordFetchOrchestrator(ILogger<HostPasswordFetchOrchestrator> logger, IDbContextFactory dbContextFactory, HostRepository hostRepository, IEncryptionProvider encryptionProvider)
        {
            _logger = logger;
            _dbContextFactory = dbContextFactory;
            _hostRepository = hostRepository;
            _encryptionProvider = encryptionProvider;
        }

        public async Task<IActionResult> Execute(string hash, string userName)
        {
            int hostId = UrlUtils.Decode(hash);
            using (IDbContext dbContext = _dbContextFactory.GetDefaultDbContext())
            {
                var hostEntity = await _hostRepository.GetByIdAsync(dbContext, hostId);
                _logger.LogInformation("User '{userName}' viewed the password for host '{hostName}' (id {hostId})", userName, hostEntity.Name, hostId);
                string password = _encryptionProvider.Decrypt(hostEntity.Password) ?? string.Empty;
                return new OkObjectResult(new { password });
            }
        }
    }
}
