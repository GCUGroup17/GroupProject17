using ClimateGSR.Models;
using ClimateGSR.Models.ViewModels;
using Microsoft.AspNet.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace ClimateGSR.Controllers
{
    //Controls the flow of a single game: starting it, showing each round,
    //handling guesses/hints/give-up, and showing the final result.
    //The game's progress is kept in the session between requests.
    public class GameController : Controller
    {
        //Game settings
        private const int Rounds = 5;       //Number of questions per game
        private const int MaxPoints = 100;  //Points for a correct answer with no hints
        private const int HintCost = 25;    //Points lost for each hint revealed
        private const int FreeHints = 2;    //the first two hints cost nothing

        //Gets the current player's game state from the session.
        //Returns null if no game has been started.
        private GameState State
        {
            get { return Session["GameState"] as GameState; }
        }

        //Creates a new game with a set of random questions, stores it in the
        //session, and sends the player to the first round.
        public ActionResult Start()
        {
            var game = new Game { Score = 0, Questions = new List<Question>() };
            var used = new HashSet<string>();   //Tracks answers already used in this game

            using (var db = new ClimateGSRDbContext())
            {
                var generator = new QuestionGenerator(db);

                //Keep generating until we have enough questions. The attempts limit
                //stops an endless loop if there aren't enough unique countries.
                for (int attempts = 0; game.Questions.Count < Rounds && attempts < 50; attempts++)
                {
                    var q = generator.GenerateQuestion();
                    if (used.Add(q.Answer))          //Add returns false if already present, so no repeated countries
                        game.Questions.Add(q);
                }
            }

            //Save the game so later requests can continue it
            Session["GameState"] = new GameState { Game = game };
            return RedirectToAction("Play");
        }

        //Shows the current round: the emissions prompt, any hints revealed so far,
        //the current score and the points still available.
        public ActionResult Play()
        {
            var s = State;
            if (s == null) return RedirectToAction("Start");           //No game in progress, so start one
            if (s.Finished) return RedirectToAction("Result");         //All rounds done, so show results

            var q = s.Current;

            //Answer is deliberately left out so it doesn't reach the browser.
            var model = new PlayViewModel
            {
                RoundNumber = s.CurrentIndex + 1,
                TotalRounds = s.Game.Questions.Count,
                Score = s.Game.Score,
                EmissionsPrompt = q.EmissionsPrompt,
                RevealedHints = q.Hints.Take(s.HintsRevealed).ToList(), //Only hints the player has unlocked
                CanRevealMore = s.HintsRevealed < q.Hints.Count,        //Hide the button when none are left
                PointsAvailable = PointsFor(s),
                Feedback = TempData["Feedback"] as string               //One-off message from the previous action
            };
            return View(model);
        }

        //Checks the player's guess. A correct guess scores points and moves to the
        //next round. A wrong guess reveals another hint, or ends the round if none remain.

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Guess(string guess)
        {
            var s = State;

            if (s == null || s.Finished)
                return RedirectToAction("Start");

            var q = s.Current;

            // Check if the player entered anything
            if (string.IsNullOrWhiteSpace(guess))
            {
                TempData["Feedback"] = "Invalid input! Please enter a country name.";
                return RedirectToAction("Play");
            }

            // Get all valid country names from the database
            using (var db = new ClimateGSRDbContext())
            {
                var countryNames = db.Countries
                    .Select(c => c.Name)
                    .ToList();

                // Check whether the guess is a real country
                bool validCountry = countryNames.Any(name =>
                    Normalise(name) == Normalise(guess));

                if (!validCountry)
                {
                    // Find the closest matching country
                    var suggestion = countryNames
                        .Select(name => new
                        {
                            Name = name,
                            Distance = CalculateDistance(
                                Normalise(guess),
                                Normalise(name))
                        })
                        .OrderBy(x => x.Distance)
                        .FirstOrDefault();

                    // Suggest a country if the spelling is close
                    if (suggestion != null && suggestion.Distance <= 3)
                    {
                        TempData["Feedback"] =
                            "Invalid country! Did you mean " +
                            suggestion.Name + "?";
                    }
                    else
                    {
                        TempData["Feedback"] =
                            "Invalid country! Please enter a real country name.";
                    }

                    // Allow another guess without losing hints or points
                    return RedirectToAction("Play");
                }
            }

            // Check whether the guess is correct
            if (Normalise(guess) == Normalise(q.Answer))
            {
                int points = PointsFor(s);
                s.Game.Score += points;

                return Advance(s,
                    "Correct! It was " + q.Answer +
                    ". +" + points + " points.");
            }

            // Wrong answer: reveal another hint if available
            if (s.HintsRevealed < q.Hints.Count)
            {
                s.HintsRevealed++;

                TempData["Feedback"] =
                    "Not quite. Here's another hint.";

                return RedirectToAction("Play");
            }

            // No hints remaining: move to next question
            return Advance(s,
                "Out of hints. It was " + q.Answer + ".");
        }


        //Reveals one more hint for the current question (costs points).
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult RevealHint()
        {
            var s = State;
            if (s == null || s.Finished) return RedirectToAction("Start");

            //Only reveal if hints remain
            if (s.HintsRevealed < s.Current.Hints.Count)
                s.HintsRevealed++;

            return RedirectToAction("Play");
        }

        //Skips current question with no points awarded, showing the answer.
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GiveUp()
        {
            var s = State;
            if (s == null || s.Finished) return RedirectToAction("Start");

            return Advance(s, "The answer was " + s.Current.Answer + ".");
        }

        //Shows final score once every round has been completed.
        public ActionResult Result()
        {
            var s = State;
            if (s == null) return RedirectToAction("Start");
            if (!s.Finished) return RedirectToAction("Play");   //Don't allow skipping ahead to results

            SaveProgress(s);
            ViewBag.ScoreSaved = User.Identity.IsAuthenticated;

            ViewBag.Feedback = TempData["Feedback"];            //Message about the final round
            return View(s.Game);
        }

        [HttpGet]
        public ActionResult Leaderboard()
        {
            using (var context = new ClimateGSRDbContext())
            {
                return View(new LeaderboardService(context).GetTopPlayers(User.Identity.GetUserId()));
            }
        }

        /// <summary>
        /// Saves the finished game's points to the logged-in player's Member row.
        /// Safe to call repeatedly: it only adds points that haven't been saved yet.
        /// </summary>
        private void SaveProgress(GameState s)
        {
            if (!User.Identity.IsAuthenticated) return;      //guests can play but nothing is saved

            int newPoints = s.Game.Score - s.PointsSaved;    //points not yet saved (0 on a page refresh)
            bool countGame = !s.GameCounted;                 //only count the game once
            if (!countGame && newPoints <= 0) return;

            string userId = User.Identity.GetUserId();

            using (var db = new ClimateGSRDbContext())
            {
                var member = db.Members.FirstOrDefault(m => m.ApplicationUserId == userId);

                if (member == null)                          //create the row if registration didn't
                {
                    member = new Member { ApplicationUserId = userId };
                    db.Members.Add(member);
                }

                if (countGame) member.GamesPlayed++;

                member.LifetimePoints += newPoints;
                member.Highscore = Math.Max(member.Highscore, s.Game.Score);
                member.PointsPerGame = member.GamesPlayed > 0
                    ? (double)member.LifetimePoints / member.GamesPlayed
                    : 0;

                db.SaveChanges();
            }

            //Only mark as saved once SaveChanges has succeeded
            s.GameCounted = true;
            s.PointsSaved = s.Game.Score;
        }

        //HELPER FUNCTIONS
        //---------------------------------------------------------------------------------------------

        //Moves on to the next question: resets the hint counter, stores a
        //feedback message for the next page, and redirects to Play or Result.
        private ActionResult Advance(GameState s, string feedback)
        {
            s.CurrentIndex++;
            s.HintsRevealed = 0;
            TempData["Feedback"] = feedback;   //TempData survives exactly one redirect
            return RedirectToAction(s.Finished ? "Result" : "Play");
        }

        //Points a correct answer is worth right now: 100 with no hints,
        //dropping by 25 per hint revealed, never below 0.
        private static int PointsFor(GameState s)
        {
            int chargedHints = Math.Max(0, s.HintsRevealed - FreeHints);
            return Math.Max(0, MaxPoints - HintCost * chargedHints);
        }

        //Prepares text for comparing guesses: trims extra spaces between and
        //around words, and lowercases it. A null guess is treated as empty.
        private static string Normalise(string text)
        {
            return string.Join(" ", (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                         .ToLowerInvariant();
        }

        private static int CalculateDistance(string a, string b)
        {
            int[,] distances = new int[a.Length + 1, b.Length + 1];

            for (int i = 0; i <= a.Length; i++)
                distances[i, 0] = i;

            for (int j = 0; j <= b.Length; j++)
                distances[0, j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;

                    distances[i, j] = Math.Min(
                        Math.Min(
                            distances[i - 1, j] + 1,
                            distances[i, j - 1] + 1),
                        distances[i - 1, j - 1] + cost);
                }
            }

            return distances[a.Length, b.Length];
        }


    }
}