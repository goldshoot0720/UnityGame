using System;
using System.Linq;
using NUnit.Framework;

namespace MoeGames.Tests
{
    public class ArcadePassportTests
    {
        static readonly DateTime Today = new DateTime(2026, 12, 31);

        [Test]
        public void ReplaysUpgradeOnceAndStampsSurviveReload()
        {
            var book = new ArcadePassport(0, 0, 0, 0, Today);
            int n = book.DailyGame(0);
            Assert.IsTrue(book.Record(n, false));
            Assert.IsFalse(book.Record(n, false));
            Assert.IsTrue(book.Record(n, true));
            Assert.IsFalse(book.Record(n, false));
            var loaded = new ArcadePassport(book.Finished, book.Won, book.Day, book.DailyFinished, Today);
            Assert.AreEqual(1, loaded.DailyScore);
            Assert.AreEqual(1, loaded.FinishCount);
            Assert.AreEqual(1, loaded.WinCount);
            Assert.IsTrue(loaded.HasWin(n));
        }

        [Test]
        public void DailyBoardChangesAcrossMidnightAndKeepsLifetimeWins()
        {
            var book = new ArcadePassport(0, 0, 0, 0, Today);
            var games = Enumerable.Range(0, ArcadePassport.DailyCount).Select(book.DailyGame).ToArray();
            Assert.AreEqual(3, games.Distinct().Count());
            foreach (int n in games) book.Record(n, true);
            Assert.AreEqual(3, book.DailyScore);
            var tomorrow = Today.AddDays(1);
            var reopened = new ArcadePassport(book.Finished, book.Won, book.Day, book.DailyFinished, tomorrow);
            book.SetDate(tomorrow);
            Assert.AreEqual(0, book.DailyScore);
            Assert.AreEqual(0, reopened.DailyScore);
            Assert.AreEqual(3, book.WinCount);
            Assert.AreNotEqual(games[0], book.DailyGame(0));
            Assert.IsTrue(book.Record(book.DailyGame(0), false));
            Assert.AreEqual(1, book.DailyScore);
            Assert.IsFalse(book.SetDate(tomorrow));
        }

        [Test]
        public void OnlyTodaysGamesCountTowardTheChallenge()
        {
            var book = new ArcadePassport(0, 0, 0, 0, Today);
            int other = Enumerable.Range(1, 12).First(n => !book.IsDaily(n));
            Assert.IsTrue(book.Record(other, true));
            Assert.AreEqual(0, book.DailyScore);
            Assert.IsFalse(book.Record(0, true));
            Assert.IsFalse(book.Record(13, false));
            Assert.AreEqual(1, book.FinishCount);
        }
    }
}
