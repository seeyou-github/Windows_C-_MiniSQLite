using System.Reflection;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniSQLite.Forms;

namespace MiniSQLite.Tests
{
    [TestClass]
    public class ProjectSmokeTests
    {
        [TestMethod]
        public void MainAssembly_IsNamedMiniSQLite()
        {
            Assembly assembly = typeof(MainForm).Assembly;
            Assert.AreEqual("MiniSQLite", assembly.GetName().Name);
        }

        [TestMethod]
        public void MainForm_DerivesFromForm()
        {
            Assert.IsTrue(typeof(Form).IsAssignableFrom(typeof(MainForm)));
        }

        [TestMethod]
        public void AboutForm_DerivesFromForm()
        {
            Assert.IsTrue(typeof(Form).IsAssignableFrom(typeof(AboutForm)));
        }

        [TestMethod]
        public void Application_HasEntryPoint()
        {
            Assembly assembly = typeof(MainForm).Assembly;
            Assert.IsNotNull(assembly.EntryPoint);
        }

        [STATestMethod]
        public void MainForm_CanBeConstructed()
        {
            using (var form = new MainForm())
            {
                StringAssert.Contains(form.Text, "MiniSQLite");
                Assert.IsTrue(form.Controls.Count > 0);
            }
        }

        [STATestMethod]
        public void AboutForm_CanBeConstructed()
        {
            using (var form = new AboutForm())
            {
                StringAssert.Contains(form.Text, "About MiniSQLite");
            }
        }
    }
}
