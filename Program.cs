public class Program
{
    public static void Main()
    {
        var calculator = new Card29ProbabilityCalculator();

        var myPosition = 2; 
        var partnerPosition = 0;

        var myHand = new List<Card>
        {
            //new Card(Suit.Hearts, Rank.Ace),
	        //new Card(Suit.Spades, Rank.Queen),
	        //new Card(Suit.Spades, Rank.Ten),  
	        //new Card(Suit.Spades, Rank.Ace),
	        //new Card(Suit.Clubs, Rank.Eight), 
	        //new Card(Suit.Clubs, Rank.King),
	        //new Card(Suit.Diamonds, Rank.Ace),
	        new Card(Suit.Clubs, Rank.Ten)  
        };

        // Cards that have been played in previous tricks
        var cardsPlayed = new List<Card>
        {
            new Card(Suit.Diamonds, Rank.Jack),
	        new Card(Suit.Clubs, Rank.Eight),
            new Card(Suit.Clubs, Rank.Jack),
            new Card(Suit.Clubs, Rank.Seven),

            new Card(Suit.Diamonds, Rank.Queen),
            new Card(Suit.Diamonds, Rank.Ace),
            new Card(Suit.Diamonds, Rank.Nine),
            new Card(Suit.Hearts, Rank.Seven),

            new Card(Suit.Clubs, Rank.Queen),
            new Card(Suit.Clubs, Rank.Ace),
            new Card(Suit.Clubs, Rank.King),
            new Card(Suit.Diamonds, Rank.Ten),

            new Card(Suit.Spades, Rank.Seven),
            new Card(Suit.Spades, Rank.Ace),
            new Card(Suit.Spades, Rank.King),
            new Card(Suit.Spades, Rank.Jack),

            new Card(Suit.Hearts, Rank.Eight),
            new Card(Suit.Hearts, Rank.Ten),
            new Card(Suit.Hearts, Rank.Ace),
            new Card(Suit.Hearts, Rank.Queen),

            new Card(Suit.Spades, Rank.Ten),
            new Card(Suit.Diamonds, Rank.Seven),
            new Card(Suit.Spades, Rank.Nine),
            new Card(Suit.Spades, Rank.Eight),

            new Card(Suit.Hearts, Rank.Jack), 
            new Card(Suit.Hearts, Rank.Nine),
            new Card(Suit.Spades, Rank.Queen),
            new Card(Suit.Diamonds, Rank.Eight),

        };

        // Current trick in progress (empty = you're leading)
        var currentTrick = new List<Card>() { new Card(Suit.Hearts, Rank.King), new Card(Suit.Clubs, Rank.Nine) };

        Suit? trumpSuit = Suit.Hearts; // null if trump not decided yet

        Console.WriteLine("=== 29 Card Game - Best Card Predictor ===\n");
        Console.WriteLine($"Trump Suit: {(trumpSuit?.ToString() ?? "NOT DECIDED")}");
        Console.WriteLine($"Your Hand: {myHand.Count} cards");
        Console.WriteLine($"Cards Played: {cardsPlayed.Count}");

        // Case 1: Trump suit is known
        if (trumpSuit.HasValue)
        {
            var (bestCard, probability, strategy) = calculator.GetBestCardFromHandWithPartner(
                myHand, cardsPlayed, currentTrick, trumpSuit, myPosition, partnerPosition);

            Console.WriteLine($"\n*** BEST CARD TO PLAY NOW ***");
            Console.WriteLine($"Card: {bestCard}");
            Console.WriteLine($"Win Probability: {probability:P1}");
            Console.WriteLine($"Strategy: {strategy}");
        }
        else
        {
            // Case 2: Trump suit not decided - show analysis for bidding
            Console.WriteLine($"\n*** TRUMP SUIT NOT DECIDED - BIDDING ANALYSIS ***");

            var (bestTrumpSuit, advantage) = calculator.GetBestTrumpSuit(myHand, cardsPlayed);
            Console.WriteLine($"Recommended Trump Suit: {bestTrumpSuit}");
            Console.WriteLine($"Hand Strength Advantage: {advantage:F1}");

            // Show best card assuming no trump for now
            var (bestCard, probability, strategy) = calculator.GetBestCardFromHandWithPartner(
                myHand, cardsPlayed, currentTrick, trumpSuit, myPosition, partnerPosition);
            Console.WriteLine($"\nBest Card (no trump): {bestCard}");
            Console.WriteLine($"Average Win Probability: {probability:P1}");
        }

        // Analyze entire hand
        Console.WriteLine($"\n=== COMPLETE HAND ANALYSIS ===");
        var handAnalysis = calculator.AnalyzeHand(myHand, cardsPlayed, trumpSuit);

        Console.WriteLine("Rank\tCard\t\t\tWin %\tRecommendation");
        Console.WriteLine("------------------------------------------------------------");

        for (int i = 0; i < handAnalysis.Count; i++)
        {
            var (card, prob, recommendation) = handAnalysis[i];
            Console.WriteLine($"{i + 1}\t{card}\t\t{prob:P1}\t{recommendation}");
        }

        // Show strategic recommendations
        Console.WriteLine($"\n=== STRATEGIC RECOMMENDATIONS ===");
        ShowStrategicAdvice(handAnalysis, trumpSuit);
    }

    private static void ShowStrategicAdvice(
        List<(Card card, double probability, string recommendation)> analysis,
        Suit? trumpSuit)
    {
        if (trumpSuit.HasValue)
        {
            var trumpCards = analysis.Where(a => a.card.Suit == trumpSuit.Value).ToList();
            var nonTrumpCards = analysis.Where(a => a.card.Suit != trumpSuit.Value).ToList();

            Console.WriteLine($"Trump Cards: {trumpCards.Count}");
            if (trumpCards.Count > 0)
            {
                var strongestTrump = trumpCards.OrderByDescending(t => t.probability).First();
                Console.WriteLine($"  - Strongest: {strongestTrump.card} ({strongestTrump.probability:P1})");
            }

            Console.WriteLine($"Non-Trump Cards: {nonTrumpCards.Count}");
            if (nonTrumpCards.Count > 0)
            {
                var strongestNonTrump = nonTrumpCards.OrderByDescending(t => t.probability).First();
                Console.WriteLine($"  - Strongest: {strongestNonTrump.card} ({strongestNonTrump.probability:P1})");
            }
        }
        else
        {
            Console.WriteLine("Trump suit not decided - Focus on:");
            var jacks = analysis.Where(a => a.card.Rank == Rank.Jack).ToList();
            var nines = analysis.Where(a => a.card.Rank == Rank.Nine).ToList();

            if (jacks.Count > 0)
                Console.WriteLine($"  - Jacks: {string.Join(", ", jacks.Select(j => j.card.Suit))} (potential trump power)");
            if (nines.Count > 0)
                Console.WriteLine($"  - Nines: {string.Join(", ", nines.Select(n => n.card.Suit))} (potential trump power)");
        }

        var weakCards = analysis.Where(a => a.probability < 0.3).ToList();
        if (weakCards.Count > 0)
        {
            Console.WriteLine($"\nWeak cards to consider discarding: {string.Join(", ", weakCards.Take(3).Select(w => w.card.ToString()))}");
        }
    }
}