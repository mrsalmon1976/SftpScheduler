using NSubstitute;
using SftpScheduler.BLL.Commands.Notification;
using SftpScheduler.BLL.Commands.Setting;
using SftpScheduler.BLL.Config;
using SftpScheduler.BLL.Data;
using SftpScheduler.Test.Common;
using SftpSchedulerService.Config;
using SftpSchedulerService.Models.Settings;
using SftpSchedulerService.ViewOrchestrators.Api.Settings;
using SftpSchedulerService.Validators;
using SftpScheduler.BLL.Validators;
using Microsoft.AspNetCore.Mvc;

namespace SftpSchedulerService.Tests.ViewOrchestrators.Api.Settings
{
	[TestFixture]
	public class SettingsUpdateOrchestratorTests
	{
		[Test]
		public async Task Execute_InvalidSettings_ReturnsBadRequestAndNothingSaved()
		{
			// setup
			IStartupSettingProvider startupSettingProvider = Substitute.For<IStartupSettingProvider>();
			startupSettingProvider.Load().Returns(new StartupSettings());
			IDbContextFactory dbContextFactory = Substitute.For<IDbContextFactory>();
			IGlobalUserSettingProvider globalUserSettingProvider = Substitute.For<IGlobalUserSettingProvider>();
			IUpsertDigestCommand upsertDigestCommand = Substitute.For<IUpsertDigestCommand>();

			ValidationResult validationResult = new ValidationResult(new[] { "Port must be between 1 and 49151", "SMTP port must be between 1 and 65535" });
			IGlobalSettingsValidator validator = Substitute.For<IGlobalSettingsValidator>();
			GlobalSettingsViewModel globalSettingsViewModel = new GlobalSettingsViewModel { Port = 0, SmtpPort = 0, MaxConcurrentJobs = 5 };
			validator.Validate(globalSettingsViewModel).Returns(validationResult);

			// execute
			var orchestrator = CreateOrchestrator(globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider
				, upsertDigestCommand: upsertDigestCommand, globalSettingsValidator: validator, dbContextFactory: dbContextFactory);
			IActionResult result = await orchestrator.Execute(globalSettingsViewModel);

			// assert
			Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
			Assert.That(((BadRequestObjectResult)result).Value, Is.SameAs(validationResult));
			await startupSettingProvider.DidNotReceive().Save(Arg.Any<StartupSettings>());
			dbContextFactory.DidNotReceive().GetDefaultDbContext();
			await globalUserSettingProvider.DidNotReceiveWithAnyArgs().UpdateChangedValue(default!, default!, default(string)!, default(string)!);
			await upsertDigestCommand.DidNotReceiveWithAnyArgs().Execute(default!, default);
		}

		[Test]
		public async Task Execute_ValidSettings_ValidatedAndReturnsOk()
		{
			// setup
			IStartupSettingProvider startupSettingProvider = Substitute.For<IStartupSettingProvider>();
			startupSettingProvider.Load().Returns(new StartupSettings());
			GlobalSettingsViewModel globalSettingsViewModel = new GlobalSettingsViewModel();
			IGlobalSettingsValidator validator = Substitute.For<IGlobalSettingsValidator>();
			validator.Validate(globalSettingsViewModel).Returns(new ValidationResult());

			// execute
			var orchestrator = CreateOrchestrator(startupSettingProvider: startupSettingProvider, globalSettingsValidator: validator);
			IActionResult result = await orchestrator.Execute(globalSettingsViewModel);

			// assert
			validator.Received(1).Validate(globalSettingsViewModel);
			Assert.That(result, Is.InstanceOf<OkResult>());
		}

		[Test]
		public async Task Execute_SmtpPasswordIgnored_PasswordNotUpdated()
		{
			// setup - this mirrors the UI default: "leave unchanged" ticked and a blank password sent
			IDbContext dbContext = Substitute.For<IDbContext>();
			IStartupSettingProvider startupSettingProvider = Substitute.For<IStartupSettingProvider>();
			startupSettingProvider.Load().Returns(new StartupSettings());
			IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
				.WithProperty(x => x.SmtpPassword, "encrypted-stored-password")
				.Build();
			GlobalSettingsViewModel globalSettingsViewModel = new GlobalSettingsViewModel { SmtpPassword = "", SmtpPasswordIgnored = true };

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			await orchestrator.Execute(globalSettingsViewModel);

			// assert
			await globalUserSettingProvider.DidNotReceive().UpdateChangedValue(Arg.Any<IDbContext>(), GlobalUserSettingKey.SmtpPassword, Arg.Any<string>(), Arg.Any<string>());
		}

		[Test]
		public void Execute_StartupSettingsChanged_Saved()
		{
			// setup
            StartupSettings startupSettings = new SubstituteBuilder<StartupSettings>().WithProperty(x => x.MaxConcurrentJobs, 2).Build();

            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
			startupSettingProvider.Load().Returns(startupSettings);

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>()
				.WithProperty(x => x.MaxConcurrentJobs, 3).Build();

			// execute
			var orchestrator = CreateOrchestrator(startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			startupSettingProvider.Received(1).Save(Arg.Any<StartupSettings>());
		}

		[Test]
		public void Execute_StartupSettingsNotChanged_NotSaved()
		{
			// setup
			int maxConcurrentJobs = Faker.RandomNumber.Next(1, 10);
			int port = Faker.RandomNumber.Next(1, 65000);
			string certificatePath = $"C:\\Temp\\{Faker.Lorem.GetFirstWord()}.json";
			string certificatePassword = Faker.Name.FullName();

			StartupSettings startupSettings = new SubstituteBuilder<StartupSettings>()
				.WithProperty(x => x.CertificatePath, certificatePath)
                .WithProperty(x => x.CertificatePassword, certificatePassword)
				.WithProperty(x => x.MaxConcurrentJobs, maxConcurrentJobs)
				.WithProperty(x => x.Port, port)
				.Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(startupSettings);
            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>()
                .WithProperty(x => x.CertificatePath, certificatePath)
                .WithProperty(x => x.CertificatePassword, certificatePassword)
                .WithProperty(x => x.MaxConcurrentJobs, maxConcurrentJobs)
                .WithProperty(x => x.Port, port)
                .Build();

            // execute
            var orchestrator = CreateOrchestrator(startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			startupSettingProvider.DidNotReceive().Save(Arg.Any<StartupSettings>());
		}


		[Test]
		public void Execute_DigestTimeChanged_IsUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
			startupSettingProvider.Load().Returns(new StartupSettings());

            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.DigestTime, 1)
                .Build();

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.DigestTime, 2).Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.DigestTime, globalUserSettingProvider.DigestTime, globalSettingsViewModel.DigestTime);
		}

		[Test]
		public void Execute_DigestTimeChanged_DigestJobUpdated()
		{
			// setup
			int digestTimeNew = Faker.RandomNumber.Next(2, 23);
			int digestTimeOld = digestTimeNew - 1;
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
				.WithProperty(x => x.DigestTime, digestTimeOld)
				.Build();
			globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.DigestTime, digestTimeOld, digestTimeNew).Returns(true);

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>()
                .WithProperty(x => x.DigestTime, digestTimeNew).Build();

			IUpsertDigestCommand upsertDigestCommand = new SubstituteBuilder<IUpsertDigestCommand>().Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider, upsertDigestCommand: upsertDigestCommand);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			upsertDigestCommand.Received(1).Execute(Arg.Any<IEnumerable<DayOfWeek>>(), digestTimeNew);
		}

		[Test]
		public void Execute_DigestDaysChanged_IsUpdated()
		{
			// setup
			DayOfWeek[] digestDaysNew = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Friday };
			string[] digestDaysNewString = digestDaysNew.Select(x => x.ToString()).ToArray();
			DayOfWeek[] digestDaysOld = { DayOfWeek.Monday, DayOfWeek.Tuesday };
			string[] digestDaysOldString = digestDaysOld.Select(x => x.ToString()).ToArray();
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());

            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.DigestDays, digestDaysOld)
                .Build();
			globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.DigestDays, Arg.Any<string[]>(), Arg.Any<string[]>()).Returns(true);
            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>()
                .WithProperty(x => x.DigestDays, digestDaysNewString).Build();

            IUpsertDigestCommand upsertDigestCommand = new SubstituteBuilder<IUpsertDigestCommand>().Build();

            // execute
            var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider, upsertDigestCommand: upsertDigestCommand);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.DigestDays, Arg.Any<string[]>(), Arg.Any<string[]>());
		}

		[Test]
		public void Execute_DigestDaysChanged_DigestJobUpdated()
		{
			// setup
			DayOfWeek[] digestDaysNew = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Friday };
            string[] digestDaysNewString = digestDaysNew.Select(x => x.ToString()).ToArray();
            DayOfWeek[] digestDaysOld = { DayOfWeek.Monday, DayOfWeek.Tuesday };
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.DigestDays, digestDaysOld)
                .Build();
            globalUserSettingProvider.UpdateChangedValue(dbContext, GlobalUserSettingKey.DigestDays, Arg.Any<string[]>(), Arg.Any<string[]>()).Returns(true);

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>()
                .WithProperty(x => x.DigestDays, digestDaysNewString).Build();
            IUpsertDigestCommand upsertDigestCommand = new SubstituteBuilder<IUpsertDigestCommand>().Build();

            // execute
            var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider, upsertDigestCommand: upsertDigestCommand);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			upsertDigestCommand.Received(1).Execute(Arg.Any<IEnumerable<DayOfWeek>>(), Arg.Any<int>());
		}

		[Test]
		public void Execute_DigestTimeAndDigestDaysNotChanged_DigestJobNotUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>().Build();

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().Build();
            IUpsertDigestCommand upsertDigestCommand = new SubstituteBuilder<IUpsertDigestCommand>().Build();

            // execute
            var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider, upsertDigestCommand: upsertDigestCommand);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			upsertDigestCommand.DidNotReceive().Execute(Arg.Any<IEnumerable<DayOfWeek>>(), Arg.Any<int>());
		}

		[Test]
		public void Execute_SmtpHostChanged_IsUpdated()
		{
			// setup
			string smtpHostNew = Guid.NewGuid().ToString();
			string smtpHostOld = Guid.NewGuid().ToString(); ;
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
				.WithProperty(x => x.SmtpHost, smtpHostOld)
				.Build();
            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.SmtpHost, smtpHostNew).Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpHost, globalUserSettingProvider.SmtpHost, globalSettingsViewModel.SmtpHost);
		}

		[Test]
		public void Execute_SmtpPortChanged_IsUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.SmtpPort, 1)
                .Build();
            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.SmtpPort, 2).Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpPort, globalUserSettingProvider.SmtpPort, globalSettingsViewModel.SmtpPort);
		}

		[Test]
		public void Execute_SmtpUserNameChanged_IsUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.SmtpUserName, "oldname")
                .Build();
            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.SmtpUserName, "newname").Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpUserName, globalUserSettingProvider.SmtpUserName, globalSettingsViewModel.SmtpUserName);
		}

		[Test]
		public void Execute_SmtpPasswordChanged_IsUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.SmtpPassword, "oldpass")
                .Build();

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>()
                .WithProperty(x => x.SmtpPassword, "newpass")
                .WithProperty(x => x.SmtpPasswordIgnored, false)
                .Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpPassword, globalUserSettingProvider.SmtpPassword, globalSettingsViewModel.SmtpPassword);
		}

		[Test]
		public void Execute_SmtpEnableSslChanged_IsUpdated()
		{
            // setup
            IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.SmtpEnableSsl, true)
                .Build();

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.SmtpEnableSsl, false).Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpEnableSsl, globalUserSettingProvider.SmtpEnableSsl, globalSettingsViewModel.SmtpEnableSsl);
		}

		[Test]
		public void Execute_SmtpFromNameChanged_IsUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.SmtpFromName, "oldname")
                .Build();
            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.SmtpFromName, "newname").Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpFromName, globalUserSettingProvider.SmtpFromName, globalSettingsViewModel.SmtpFromName);
		}

		[Test]
		public void Execute_SmtpFromEmailChanged_IsUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
            IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
            startupSettingProvider.Load().Returns(new StartupSettings());
            IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
                .WithProperty(x => x.SmtpFromEmail, "oldemail")
                .Build();

            GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.SmtpFromEmail, "newemail").Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.SmtpFromEmail, globalUserSettingProvider.SmtpFromEmail, globalSettingsViewModel.SmtpFromEmail);
		}

		[Test]
		public void Execute_FileLogRetentionDaysChanged_IsUpdated()
		{
			// setup
			IDbContext dbContext = new SubstituteBuilder<IDbContext>().Build();
			IStartupSettingProvider startupSettingProvider = new SubstituteBuilder<IStartupSettingProvider>().Build();
			startupSettingProvider.Load().Returns(new StartupSettings());
			IGlobalUserSettingProvider globalUserSettingProvider = new SubstituteBuilder<IGlobalUserSettingProvider>()
				.WithProperty(x => x.FileLogRetentionDays, 365)
				.Build();
			GlobalSettingsViewModel globalSettingsViewModel = new SubstituteBuilder<GlobalSettingsViewModel>().WithProperty(x => x.FileLogRetentionDays, 0).Build();

			// execute
			var orchestrator = CreateOrchestrator(dbContext: dbContext, globalUserSettingProvider: globalUserSettingProvider, startupSettingProvider: startupSettingProvider);
			orchestrator.Execute(globalSettingsViewModel);

			// assert
			globalUserSettingProvider.Received(1).UpdateChangedValue(dbContext, GlobalUserSettingKey.FileLogRetentionDays, 365, 0);
		}

		private ISettingsUpdateOrchestrator CreateOrchestrator(IDbContext? dbContext = null
			, IGlobalUserSettingProvider? globalUserSettingProvider = null
			, IStartupSettingProvider? startupSettingProvider = null
			, IUpsertDigestCommand? upsertDigestCommand = null
			, IUpsertGlobalUserSettingCommand? upsertGlobalUserSettingCommand = null
			, IGlobalSettingsValidator? globalSettingsValidator = null
			, IDbContextFactory? dbContextFactory = null
			)
		{
			dbContext ??= Substitute.For<IDbContext>();
			globalUserSettingProvider ??= Substitute.For<IGlobalUserSettingProvider>();
			startupSettingProvider ??= Substitute.For<IStartupSettingProvider>();
			upsertDigestCommand ??= Substitute.For<IUpsertDigestCommand>();
			upsertGlobalUserSettingCommand ??= Substitute.For<IUpsertGlobalUserSettingCommand>();

			// by default, settings are valid - validation rules themselves are tested in GlobalSettingsValidatorTests
			if (globalSettingsValidator == null)
			{
				globalSettingsValidator = Substitute.For<IGlobalSettingsValidator>();
				globalSettingsValidator.Validate(Arg.Any<GlobalSettingsViewModel>()).Returns(new ValidationResult());
			}

			if (dbContextFactory == null)
			{
				dbContextFactory = Substitute.For<IDbContextFactory>();
				dbContextFactory.GetDefaultDbContext().Returns(dbContext);
			}

			return new SettingsUpdateOrchestrator(dbContextFactory, globalUserSettingProvider, startupSettingProvider, upsertDigestCommand, upsertGlobalUserSettingCommand, globalSettingsValidator);
		}


	}
}
