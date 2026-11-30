using GitTfs.Commands;
using GitTfs.Core;
using GitTfs.Core.Changes.Git;
using GitTfs.Core.TfsInterop;
using Xunit;
using System.Diagnostics;
using Moq;

namespace GitTfs.Test.Core
{
    public class TfsWorkspaceTests : BaseTest, IDisposable
    {
        private TfsWorkspace tfsWorkspace;
        private Mock<IWorkspace> workspace;
        CheckinOptions checkinOptions = new CheckinOptions();

        public TfsWorkspaceTests()
        {
            workspace = new Mock<IWorkspace>();
            string localDirectory = string.Empty;
            TfsChangesetInfo contextVersion = new Mock<TfsChangesetInfo>().Object;
            var remoteMock = new Mock<IGitTfsRemote>();
            remoteMock.SetupAllProperties();
            remoteMock.SetupGet(x => x.Repository).Returns(new Mock<IGitRepository>().Object);
            IGitTfsRemote remote = remoteMock.Object;
            ITfsHelper tfsHelper = new Mock<ITfsHelper>().Object;
            CheckinPolicyEvaluator policyEvaluator = new CheckinPolicyEvaluator();

            tfsWorkspace = new TfsWorkspace(workspace.Object, localDirectory, contextVersion, remote, checkinOptions,
                tfsHelper, policyEvaluator);
        }


        [Fact]
        public void Nothing_to_checkin()
        {
            workspace.Setup(w => w.GetPendingChanges()).Returns((IPendingChange[]) null);

            var ex = Assert.Throws<GitTfsException>(() =>
            {
                var result = tfsWorkspace.Checkin(checkinOptions);
            });

            Assert.Equal("Nothing to checkin!", ex.Message);
        }

        [Fact]
        public void Checkin_failed()
        {
            IPendingChange pendingChange = new Mock<IPendingChange>().Object;
            IPendingChange[] allPendingChanges = new IPendingChange[] { pendingChange };
            workspace.Setup(w => w.GetPendingChanges()).Returns(allPendingChanges);

            ICheckinEvaluationResult checkinEvaluationResult =
                new StubbedCheckinEvaluationResult();

            workspace.Setup(w => w.EvaluateCheckin(
                                    It.IsAny<TfsCheckinEvaluationOptions>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>()))
                    .Returns(checkinEvaluationResult);

            workspace.Setup(w => w.Checkin(
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>(),
                                    It.IsAny<TfsPolicyOverrideInfo>(),
                                    It.IsAny<bool>()))
                      .Returns(0);

            var ex = Assert.Throws<GitTfsException>(() =>
            {
                var result = tfsWorkspace.Checkin(checkinOptions);
            });

            Assert.Equal("Checkin failed!", ex.Message);
        }

        [Fact]
        public void Policy_failed()
        {
            var logger = new StringWriter();
            Trace.Listeners.Add(new TextWriterTraceListener(logger));

            IPendingChange pendingChange = new Mock<IPendingChange>().Object;
            IPendingChange[] allPendingChanges = new IPendingChange[] { pendingChange };
            workspace.Setup(w => w.GetPendingChanges()).Returns(allPendingChanges);

            ICheckinEvaluationResult checkinEvaluationResult =
                new StubbedCheckinEvaluationResult()
                        .WithPoilicyFailure("No work items associated.");

            workspace.Setup(w => w.EvaluateCheckin(
                                    It.IsAny<TfsCheckinEvaluationOptions>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>()))
                    .Returns(checkinEvaluationResult);

            workspace.Setup(w => w.Checkin(
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>(),
                                    It.IsAny<TfsPolicyOverrideInfo>(),
                                    It.IsAny<bool>()))
                      .Returns(0);

            var ex = Assert.Throws<GitTfsException>(() =>
            {
                var result = tfsWorkspace.Checkin(checkinOptions);
            });

            Assert.Equal("No changes checked in.", ex.Message);
            Assert.Contains("[ERROR] Policy: No work items associated.", logger.ToString());
        }

        [Fact]
        public void Policy_failed_and_Force_without_an_OverrideReason()
        {
            var logger = new StringWriter();
            Trace.Listeners.Add(new TextWriterTraceListener(logger));

            IPendingChange pendingChange = new Mock<IPendingChange>().Object;
            IPendingChange[] allPendingChanges = new IPendingChange[] { pendingChange };
            workspace.Setup(w => w.GetPendingChanges()).Returns(allPendingChanges);

            ICheckinEvaluationResult checkinEvaluationResult =
                new StubbedCheckinEvaluationResult()
                        .WithPoilicyFailure("No work items associated.");

            checkinOptions.Force = true;

            workspace.Setup(w => w.EvaluateCheckin(
                                    It.IsAny<TfsCheckinEvaluationOptions>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>()))
                    .Returns(checkinEvaluationResult);

            workspace.Setup(w => w.Checkin(
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>(),
                                    It.IsAny<TfsPolicyOverrideInfo>(),
                                    It.IsAny<bool>()))
                      .Returns(0);

            var ex = Assert.Throws<GitTfsException>(() =>
            {
                var result = tfsWorkspace.Checkin(checkinOptions);
            });

            Assert.Equal("A reason must be supplied (-f REASON) to override the policy violations.", ex.Message);
            Assert.Contains("[ERROR] Policy: No work items associated.", logger.ToString());
        }

        [Fact]
        public void Policy_failed_and_Force_with_an_OverrideReason()
        {
            var logger = new StringWriter();
            Trace.Listeners.Add(new TextWriterTraceListener(logger));

            IPendingChange pendingChange = new Mock<IPendingChange>().Object;
            IPendingChange[] allPendingChanges = new IPendingChange[] { pendingChange };
            workspace.Setup(w => w.GetPendingChanges()).Returns(allPendingChanges);

            ICheckinEvaluationResult checkinEvaluationResult =
                new StubbedCheckinEvaluationResult()
                        .WithPoilicyFailure("No work items associated.");

            checkinOptions.Force = true;
            checkinOptions.OverrideReason = "no work items";

            workspace.Setup(w => w.EvaluateCheckin(
                                    It.IsAny<TfsCheckinEvaluationOptions>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>()))
                    .Returns(checkinEvaluationResult);

            workspace.Setup(w => w.Checkin(
                                    It.IsAny<IPendingChange[]>(),
                                    It.IsAny<string>(),
                                    It.IsAny<string>(),
                                    It.IsAny<ICheckinNote>(),
                                    It.IsAny<IEnumerable<IWorkItemCheckinInfo>>(),
                                    It.IsAny<TfsPolicyOverrideInfo>(),
                                    It.IsAny<bool>())).Returns(1);

            var result = tfsWorkspace.Checkin(checkinOptions);

            Assert.Contains("[OVERRIDDEN] Policy: No work items associated.", logger.ToString());
        }

        private TfsWorkspace CreateWorkspace(string localDirectory, out Mock<IWorkspace> workspaceMock)
        {
            workspaceMock = new Mock<IWorkspace>();
            var contextVersion = new Mock<TfsChangesetInfo>().Object;
            var remoteMock = new Mock<IGitTfsRemote>();
            remoteMock.SetupAllProperties();
            remoteMock.SetupGet(x => x.Repository).Returns(new Mock<IGitRepository>().Object);
            var tfsHelper = new Mock<ITfsHelper>().Object;
            var policyEvaluator = new CheckinPolicyEvaluator();

            return new TfsWorkspace(workspaceMock.Object, localDirectory, contextVersion, remoteMock.Object,
                new CheckinOptions(), tfsHelper, policyEvaluator);
        }

        [Theory]
        [InlineData("file.txt", new[] { "file.txt" })]
        [InlineData("sub/file.txt", new[] { "sub", "file.txt" })]
        [InlineData(@"sub\file.txt", new[] { "sub", "file.txt" })]
        [InlineData("..file.txt", new[] { "..file.txt" })]
        [InlineData("sub/../file.txt", new[] { "file.txt" })]
        public void GetLocalPath_allows_paths_inside_workspace(string relativePath, string[] expectedSegments)
        {
            var workspaceDir = Path.Combine(Path.GetTempPath(), "git-tfs-test", ".git", "~w");
            var sut = CreateWorkspace(workspaceDir, out _);

            var expected = Path.GetFullPath(Path.Combine(new[] { workspaceDir }.Concat(expectedSegments).ToArray()));
            Assert.Equal(expected, sut.GetLocalPath(relativePath));
        }

        [Fact]
        public void GetLocalPath_allows_paths_when_workspace_directory_has_trailing_separator()
        {
            var workspaceDir = Path.Combine(Path.GetTempPath(), "git-tfs-test", ".git", "~w") + Path.DirectorySeparatorChar;
            var sut = CreateWorkspace(workspaceDir, out _);

            var expected = Path.GetFullPath(Path.Combine(workspaceDir, "dir", "file.txt"));
            Assert.Equal(expected, sut.GetLocalPath("dir/file.txt"));
        }

        [Fact]
        public void GetLocalPath_enforces_containment_for_relative_workspace_directory()
        {
            var workspaceDir = Path.Combine(".git", "~w");
            var sut = CreateWorkspace(workspaceDir, out _);

            var expected = Path.GetFullPath(Path.Combine(workspaceDir, "dir", "file.txt"));
            Assert.Equal(expected, sut.GetLocalPath("dir/file.txt"));
            Assert.Throws<GitTfsException>(() => sut.GetLocalPath(@"..\config"));
        }

        [Theory]
        [InlineData(@"..\config")]
        [InlineData("../config")]
        [InlineData(@"sub\..\..\config")]
        [InlineData("sub/../../config")]
        [InlineData(@"..\~w2\file.txt")]
        [InlineData("../~w2/file.txt")]
        [InlineData(@"C:\Windows\evil.txt")]
        [InlineData("C:evil.txt")]
        [InlineData(@"\config")]
        [InlineData("/config")]
        [InlineData(@"\\server\share\file.txt")]
        [InlineData(@"\\?\C:\evil.txt")]
        [InlineData(".")]
        [InlineData("./")]
        [InlineData(@".\")]
        [InlineData("sub/..")]
        [InlineData("sub/../")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void GetLocalPath_rejects_paths_outside_or_equal_to_workspace(string invalidPath)
        {
            var workspaceDir = Path.Combine(Path.GetTempPath(), "git-tfs-test", ".git", "~w");
            var sut = CreateWorkspace(workspaceDir, out _);

            Assert.Throws<GitTfsException>(() => sut.GetLocalPath(invalidPath));
        }

        [Fact]
        public void Add_rejects_escaping_path_before_copying_blob_or_pending_add()
        {
            var workspaceDir = Path.Combine(Path.GetTempPath(), "git-tfs-test", ".git", "~w");
            var sut = CreateWorkspace(workspaceDir, out var workspaceMock);
            var repoMock = new Mock<IGitRepository>();
            var changeInfo = GitChangeInfo.Parse(":000000 100644 0000000000000000000000000000000000000000 01234567ab01234567ab01234567ab01234567ab A\0..\\config\0");
            var addChange = new Add(repoMock.Object, changeInfo);

            Assert.Throws<GitTfsException>(() => addChange.Apply(sut));

            repoMock.Verify(r => r.CopyBlob(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            workspaceMock.Verify(w => w.PendAdd(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void Modify_rejects_escaping_path_before_copying_blob_or_pending_edit()
        {
            var workspaceDir = Path.Combine(Path.GetTempPath(), "git-tfs-test", ".git", "~w");
            var sut = CreateWorkspace(workspaceDir, out var workspaceMock);
            var repoMock = new Mock<IGitRepository>();
            var changeInfo = GitChangeInfo.Parse(":100644 100644 abcdef0123abcdef0123abcdef0123abcdef0123 01234567ab01234567ab01234567ab01234567ab M\0..\\config\0");
            var modifyChange = new Modify(repoMock.Object, changeInfo);

            Assert.Throws<GitTfsException>(() => modifyChange.Apply(sut));

            repoMock.Verify(r => r.CopyBlob(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            workspaceMock.Verify(w => w.PendEdit(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void RenameEdit_rejects_escaping_destination_before_pending_rename_or_copying_blob()
        {
            var workspaceDir = Path.Combine(Path.GetTempPath(), "git-tfs-test", ".git", "~w");
            var sut = CreateWorkspace(workspaceDir, out var workspaceMock);
            workspaceMock.Setup(w => w.PendEdit(It.IsAny<string>())).Returns(1);
            var repoMock = new Mock<IGitRepository>();
            var changeInfo = GitChangeInfo.Parse(":100644 100644 abcdef0123abcdef0123abcdef0123abcdef0123 01234567ab01234567ab01234567ab01234567ab R100\0valid.txt\0..\\config\0");
            var renameChange = new RenameEdit(repoMock.Object, changeInfo);

            Assert.Throws<GitTfsException>(() => renameChange.Apply(sut));

            workspaceMock.Verify(w => w.PendRename(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            repoMock.Verify(r => r.CopyBlob(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public void Delete_rejects_escaping_path_before_pending_delete()
        {
            var workspaceDir = Path.Combine(Path.GetTempPath(), "git-tfs-test", ".git", "~w");
            var sut = CreateWorkspace(workspaceDir, out var workspaceMock);
            var changeInfo = GitChangeInfo.Parse(":100644 000000 abcdef0123abcdef0123abcdef0123abcdef0123 0000000000000000000000000000000000000000 D\0..\\config\0");
            var deleteChange = new Delete(changeInfo);

            Assert.Throws<GitTfsException>(() => deleteChange.Apply(sut));

            workspaceMock.Verify(w => w.PendDelete(It.IsAny<string>()), Times.Never);
        }

        public void Dispose()
        {
            Trace.Listeners.Clear(); ;
        }
    }
}
