using System.Collections.Generic;

namespace ProjectTroll.UI
{
    /// <summary>
    /// The line shown under "DEATH n": picked by what killed you, how often the same thing has, and
    /// how many times you have died here and overall. Never the same line twice in a row.
    /// </summary>
    public static class DeathQuotes
    {
        private static readonly Dictionary<string, string[]> ByCause = new Dictionary<string, string[]>
        {
            ["spikes"] = new[] { "SPIKES 1, YOU 0.", "POINTY END FIRST, HUH?", "THEY WERE SHARP. WHO KNEW.",
                "YOU MADE THE SPIKES HAPPY.", "THAT WAS A POKE-Y CHOICE.", "OUCH. JUST... OUCH." },
            ["crusher"] = new[] { "FLAT IS A LOOK.", "IT WAS HANGING THERE FOR A REASON.", "PANCAKE MODE: ON.",
                "LOOK UP. SERIOUSLY.", "SQUISH.", "IT SAW YOU COMING." },
            ["arrow"] = new[] { "THAT ONE HAD YOUR NAME ON IT.", "BULLSEYE.", "SHOULD HAVE JUMPED.",
                "IT CAME FROM OFF-SCREEN. RUDE.", "ARROW 1, KNEES 0.", "WATCH THE EDGE OF THE SCREEN." },
            ["chaser"] = new[] { "IT WAS RIGHT BEHIND YOU.", "STATUES DON'T MOVE. MOSTLY.", "YOU STOPPED. IT DIDN'T.",
                "RUN. DON'T THINK. RUN.", "A HUG FROM THE STATUE." },
            ["boulder"] = new[] { "FORECAST: ROCKS.", "THE SHADOW WAS A HINT.", "SKY 1, YOU 0.", "BONK.",
                "IT AIMED. YOU DIDN'T DODGE." },
            ["lava"] = new[] { "TOO HOT TO HANDLE.", "THE FLOOR IS LAVA. LITERALLY.", "MEDIUM WELL.",
                "WARM WELCOME, RIGHT?" },
            ["floor"] = new[] { "THE FLOOR HAD OTHER PLANS.", "SOLID GROUND IS A MYTH.", "THAT LOOKED SAFE.",
                "BYE, FLOOR.", "TRUST ISSUES YET?", "IT WAS FINE A SECOND AGO." },
            ["fall"] = new[] { "GRAVITY WINS AGAIN.", "MIND THE GAP.", "SO CLOSE. NOT REALLY.", "DOWN YOU GO.",
                "JUMP A BIT MORE NEXT TIME." },
            ["other"] = new[] { "CLASSIC.", "WHO PUT THAT THERE?", "YOUR SENSES LIED.", "OOPS.", "AGAIN!" },
        };

        private static readonly string[] Streak =
        {
            "THE SAME TRAP. AGAIN.", "MAYBE TRY SOMETHING ELSE?", "IT'S NOT GOING TO CHANGE.",
            "YOU AND THAT TRAP: A LOVE STORY.", "DEFINITION OF INSANITY...",
        };

        private static string lastCause, lastLine;
        private static int streak;
        private static int seed = 17;

        /// <summary>levelDeaths and totalDeaths include this death.</summary>
        public static string Pick(string cause, int levelDeaths, int totalDeaths)
        {
            if (string.IsNullOrEmpty(cause) || !ByCause.ContainsKey(cause)) cause = "other";
            streak = cause == lastCause ? streak + 1 : 1;
            lastCause = cause;

            string line = Milestone(levelDeaths, totalDeaths);
            if (line == null && streak >= 3 && streak % 2 == 1) line = streak >= 7
                ? $"{streak} TIMES. SAME WAY. IMPRESSIVE."
                : Choose(Streak);
            if (line == null) line = Choose(ByCause[cause]);
            lastLine = line;
            return line;
        }

        private static string Milestone(int level, int total)
        {
            switch (total)
            {
                case 1: return "FIRST OF MANY.";
                case 50: return "50 DEATHS. THE GAME IS PROUD.";
                case 100: return "100 DEATHS! A WHOLE CENTURY.";
                case 250: return "250. HAVE YOU TRIED NOT DYING?";
                case 500: return "500 DEATHS. WE SHOULD TALK.";
                case 1000: return "1000. YOU'RE PART OF THE LEVELS NOW.";
            }
            switch (level)
            {
                case 10: return "10 HERE. IT'S EASY. (IT'S NOT.)";
                case 25: return "25 HERE. THE LEVEL IS LAUGHING.";
                case 50: return "50 HERE. BREATHE. THEN DIE AGAIN.";
                case 100: return "100 ON ONE LEVEL. LEGENDARY.";
            }
            return null;
        }

        private static string Choose(string[] lines)
        {
            for (int tries = 0; tries < 4; tries++)
            {
                seed = seed * 1103515245 + 12345;
                string s = lines[(int)((uint)seed >> 8) % lines.Length];
                if (s != lastLine) return s;
            }
            return lines[0] != lastLine ? lines[0] : lines[lines.Length - 1];
        }

        /// <summary>Tests: forget the streak and last line.</summary>
        public static void ResetForTests() { lastCause = lastLine = null; streak = 0; seed = 17; }
    }
}
