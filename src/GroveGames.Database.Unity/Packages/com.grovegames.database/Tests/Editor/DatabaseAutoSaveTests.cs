using System;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace GroveGames.Database.Unity.Editor.Tests
{
    [NoAutoStaticsCleanup]
    public sealed class DatabaseAutoSaveTests
    {
        private static readonly MethodInfo s_invokeFocusChanged = typeof(Application).GetMethod("InvokeFocusChanged", BindingFlags.NonPublic | BindingFlags.Static)!;

        [Test]
        public void FocusLost_SavesDatabase()
        {
            var database = new CountingDatabase();

            using (new DatabaseAutoSave(database))
            {
                s_invokeFocusChanged.Invoke(null, new object[] { false });
            }

            Assert.That(database.Saves, Is.EqualTo(1));
        }

        [Test]
        public void FocusGained_DoesNotSave()
        {
            var database = new CountingDatabase();

            using (new DatabaseAutoSave(database))
            {
                s_invokeFocusChanged.Invoke(null, new object[] { true });
            }

            Assert.That(database.Saves, Is.EqualTo(0));
        }

        [Test]
        public void Dispose_StopsSaving()
        {
            var database = new CountingDatabase();
            new DatabaseAutoSave(database).Dispose();

            s_invokeFocusChanged.Invoke(null, new object[] { false });

            Assert.That(database.Saves, Is.EqualTo(0));
        }

        [Test]
        public void DisposedDuringFocusLost_DoesNotSave()
        {
            var database = new CountingDatabase();
            DatabaseAutoSave? autoSave = null;
            Action<bool> disposeFirst = _ => autoSave?.Dispose();
            Application.focusChanged += disposeFirst;
            autoSave = new DatabaseAutoSave(database);

            try
            {
                s_invokeFocusChanged.Invoke(null, new object[] { false });
            }
            finally
            {
                Application.focusChanged -= disposeFirst;
                autoSave.Dispose();
            }

            Assert.That(database.Saves, Is.EqualTo(0));
        }

        [Test]
        public void Tick_PastTheInterval_Saves()
        {
            var database = new CountingDatabase();

            using (var autoSave = new DatabaseAutoSave(database, 10f))
            {
                autoSave.Tick(6f);
                autoSave.Tick(6f);
                autoSave.Tick(6f);
            }

            Assert.That(database.Saves, Is.EqualTo(1));
        }

        [Test]
        public void Tick_WhileUnfocused_DoesNotSave()
        {
            var database = new CountingDatabase();

            using (var autoSave = new DatabaseAutoSave(database, 10f))
            {
                s_invokeFocusChanged.Invoke(null, new object[] { false });
                autoSave.Tick(20f);
            }

            Assert.That(database.Saves, Is.EqualTo(1));
        }

        [Test]
        public void Tick_IntervalZero_NeverSaves()
        {
            var database = new CountingDatabase();

            using (var autoSave = new DatabaseAutoSave(database, 0f))
            {
                autoSave.Tick(1000f);
            }

            Assert.That(database.Saves, Is.Zero);
        }

        [Test]
        public void FocusLost_SaveThrows_LogsAndKeepsOtherHandlers()
        {
            var database = new CountingDatabase { IsThrowing = true };
            var otherHandlerRan = false;
            Action<bool> other = _ => otherHandlerRan = true;
            LogAssert.Expect(LogType.Exception, new Regex("disk full"));

            using (new DatabaseAutoSave(database))
            {
                Application.focusChanged += other;

                try
                {
                    s_invokeFocusChanged.Invoke(null, new object[] { false });
                }
                finally
                {
                    Application.focusChanged -= other;
                }
            }

            Assert.That(otherHandlerRan, Is.True);
        }

        private sealed class CountingDatabase : IDatabase
        {
            private int _saves;

            public int Saves => _saves;
            public bool IsThrowing { get; set; }

            public IDocument<T> GetDocument<T>(string name) where T : new()
            {
                throw new NotSupportedException();
            }

            public IDocumentCollection<TKey, T> GetDocumentCollection<TKey, T>(string name, Func<T, TKey> keySelector) where TKey : notnull
            {
                throw new NotSupportedException();
            }

            public void Clear()
            {
                throw new NotSupportedException();
            }

            public void Save()
            {
                if (IsThrowing)
                {
                    throw new System.IO.IOException("disk full");
                }

                _saves++;
            }

            public void Dispose()
            {
            }
        }
    }
}
