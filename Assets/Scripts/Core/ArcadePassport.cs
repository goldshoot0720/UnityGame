using System;

namespace MoeGames
{
    // One bit per game. A replay can upgrade a finish to a win and never erases a stamp.
    public sealed class ArcadePassport
    {
        const int AllGames = (1 << 12) - 1;
        static readonly int[,] Groups = { { 1, 2, 3, 5 }, { 7, 4, 12, 11 }, { 9, 6, 8, 10 } };
        public const int DailyCount = 3;
        public int Finished { get; private set; }
        public int Won { get; private set; }
        public int DailyFinished { get; private set; }
        public int Day { get; private set; }
        public int FinishCount => Count(Finished);
        public int WinCount => Count(Won);
        public int DailyScore => Count(DailyFinished);

        public ArcadePassport(int finished, int won, int day, int dailyFinished, DateTime today)
        {
            Won = won & AllGames;
            Finished = (finished | Won) & AllGames;
            Day = DayNumber(today);
            if (day == Day) DailyFinished = dailyFinished & DailyMask();
        }

        static int DayNumber(DateTime date) => (int)(date.Date.Ticks / TimeSpan.TicksPerDay);
        static int Bit(int game) => game >= 1 && game <= 12 ? 1 << (game - 1) : 0;
        static int Count(int mask)
        {
            int count = 0;
            while (mask != 0) { mask &= mask - 1; count++; }
            return count;
        }

        public bool SetDate(DateTime date)
        {
            int day = DayNumber(date);
            if (Day == day) return false;
            Day = day;
            DailyFinished = 0;
            return true;
        }

        public int DailyGame(int slot)
        {
            // Rotate within each genre group, with different offsets across four-day blocks.
            int block = Day / 4;
            int index = (Day % 4 + (slot == 1 ? block % 4 : slot == 2 ? block / 4 % 4 : 0)) % 4;
            return Groups[slot, index];
        }

        int DailyMask() => Bit(DailyGame(0)) | Bit(DailyGame(1)) | Bit(DailyGame(2));
        public bool HasFinish(int game) => (Finished & Bit(game)) != 0;
        public bool HasWin(int game) => (Won & Bit(game)) != 0;
        public bool IsDaily(int game) => (DailyMask() & Bit(game)) != 0;
        public bool HasDaily(int game) => (DailyFinished & Bit(game)) != 0;

        public bool Record(int game, bool won)
        {
            int bit = Bit(game);
            int before = Finished, beforeWin = Won, beforeDaily = DailyFinished;
            Finished |= bit;
            if (won) Won |= bit;
            DailyFinished |= DailyMask() & bit;
            return before != Finished || beforeWin != Won || beforeDaily != DailyFinished;
        }
    }
}
