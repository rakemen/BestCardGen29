/// <summary>
/// Calculate win probability when trump suit is unknown
/// </summary>    /// <summary>
/// Calculate win probability considering current game context
/// </summary>using System;
using System.Collections.Generic;
using System.Linq;

public enum Suit
{
    Hearts, Diamonds, Clubs, Spades
}

public enum Rank
{
    Jack = 11, Nine = 9, Ace = 1, Ten = 10, King = 13, Queen = 12, Seven = 7, Eight = 8
}

public class Card
{
    public Suit Suit { get; set; }
    public Rank Rank { get; set; }

    public Card(Suit suit, Rank rank)
    {
        Suit = suit;
        Rank = rank;
    }

    public override string ToString()
    {
        return $"{Rank} of {Suit}";
    }

    public override bool Equals(object obj)
    {
        if (obj is Card other)
            return Suit == other.Suit && Rank == other.Rank;
        return false;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Suit, Rank);
    }
}

public class Card29ProbabilityCalculator
{
    private static readonly Rank[] GameRanks = { Rank.Jack, Rank.Nine, Rank.Ace, Rank.Ten, Rank.King, Rank.Queen, Rank.Seven, Rank.Eight };
    private List<Card> allCards;

    public Card29ProbabilityCalculator()
    {
        InitializeAllCards();
    }

    private void InitializeAllCards()
    {
        allCards = new List<Card>();
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            foreach (Rank rank in GameRanks)
            {
                allCards.Add(new Card(suit, rank));
            }
        }
    }

    /// <summary>
    /// Calculate probability of each remaining card being the winning card
    /// </summary>
    /// <param name="knownCards">Cards that are known/visible to the player</param>
    /// <param name="trumpSuit">The trump suit for this round</param>
    /// <returns>Dictionary with each possible card and its probability</returns>
    public Dictionary<Card, double> CalculateWinningCardProbabilities(List<Card> knownCards, Suit trumpSuit)
    {
        var remainingCards = allCards.Except(knownCards).ToList();
        var probabilities = new Dictionary<Card, double>();

        if (remainingCards.Count == 0)
            return probabilities;

        foreach (var card in remainingCards)
        {
            double probability = CalculateCardWinProbability(card, remainingCards, trumpSuit);
            probabilities[card] = probability;
        }

        return probabilities.OrderByDescending(kvp => kvp.Value).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
    }

    /// <summary>
    /// Calculate the probability that a specific card will be the winning card
    /// </summary>
    private double CalculateCardWinProbability(Card targetCard, List<Card> remainingCards, Suit trumpSuit)
    {
        double winProbability = 0.0;
        int totalScenarios = 0;

        // For simplicity, we'll use a Monte Carlo approach
        // In a real implementation, you might want to use exact combinatorial calculations

        Random random = new Random(42); // Fixed seed for reproducible results
        int simulations = 10000;

        for (int sim = 0; sim < simulations; sim++)
        {
            var shuffledRemaining = remainingCards.OrderBy(x => random.Next()).ToList();

            // Simulate a trick where this card might be played
            var trickCards = new List<Card> { targetCard };

            // Add 3 more cards from remaining cards (simulating other players)
            for (int i = 0; i < 3 && i < shuffledRemaining.Count - 1; i++)
            {
                if (!shuffledRemaining[i].Equals(targetCard))
                    trickCards.Add(shuffledRemaining[i]);
            }

            if (trickCards.Count == 4 && IsWinningCard(targetCard, trickCards, trumpSuit))
            {
                winProbability++;
            }
            totalScenarios++;
        }

        return totalScenarios > 0 ? winProbability / totalScenarios : 0.0;
    }

    /// <summary>
    /// Determine if a card wins the trick based on 29 card game rules
    /// </summary>
    private bool IsWinningCard(Card targetCard, List<Card> trickCards, Suit trumpSuit)
    {
        if (trickCards.Count == 0) return false;

        var leadSuit = trickCards[0].Suit;
        Card winningCard = trickCards[0];

        foreach (var card in trickCards)
        {
            if (IsStrongerCard(card, winningCard, leadSuit, trumpSuit))
            {
                winningCard = card;
            }
        }

        return winningCard.Equals(targetCard);
    }

    /// <summary>
    /// Determine if card1 is stronger than card2 based on 29 rules
    /// </summary>
    private bool IsStrongerCard(Card card1, Card card2, Suit leadSuit, Suit trumpSuit)
    {
        // Trump cards always win over non-trump cards
        bool card1IsTrump = card1.Suit == trumpSuit;
        bool card2IsTrump = card2.Suit == trumpSuit;

        if (card1IsTrump && !card2IsTrump) return true;
        if (!card1IsTrump && card2IsTrump) return false;

        // Both trump or both non-trump
        if (card1IsTrump && card2IsTrump)
        {
            // Compare trump card strengths
            return GetTrumpCardStrength(card1.Rank) > GetTrumpCardStrength(card2.Rank);
        }

        // Both non-trump cards
        // Must follow suit if possible
        bool card1FollowsSuit = card1.Suit == leadSuit;
        bool card2FollowsSuit = card2.Suit == leadSuit;

        if (card1FollowsSuit && !card2FollowsSuit) return true;
        if (!card1FollowsSuit && card2FollowsSuit) return false;

        // Both follow suit or both don't follow suit
        if (card1FollowsSuit && card2FollowsSuit)
        {
            return GetNonTrumpCardStrength(card1.Rank) > GetNonTrumpCardStrength(card2.Rank);
        }

        // Neither follows suit - first played wins
        return false;
    }

    /// <summary>
    /// Get card strength for trump suit (Jack and Nine are highest)
    /// </summary>
    private int GetTrumpCardStrength(Rank rank)
    {
        return rank switch
        {
            Rank.Jack => 8,
            Rank.Nine => 7,
            Rank.Ace => 6,
            Rank.Ten => 5,
            Rank.King => 4,
            Rank.Queen => 3,
            Rank.Seven => 2,
            Rank.Eight => 1,
            _ => 0
        };
    }

    /// <summary>
    /// Get card strength for non-trump suits
    /// </summary>
    private int GetNonTrumpCardStrength(Rank rank)
    {
        return rank switch
        {
            Rank.Ace => 8,
            Rank.Ten => 7,
            Rank.King => 6,
            Rank.Queen => 5,
            Rank.Jack => 4,
            Rank.Nine => 3,
            Rank.Eight => 2,
            Rank.Seven => 1,
            _ => 0
        };
    }

    /// <summary>
    /// Calculate simple probability based on remaining cards
    /// </summary>
    public Dictionary<Card, double> CalculateBasicProbabilities(List<Card> knownCards)
    {
        var remainingCards = allCards.Except(knownCards).ToList();
        var probabilities = new Dictionary<Card, double>();

        double uniformProbability = remainingCards.Count > 0 ? 1.0 / remainingCards.Count : 0.0;

        foreach (var card in remainingCards)
        {
            probabilities[card] = uniformProbability;
        }

        return probabilities;
    }

    /// <summary>
    /// Get cards with highest probability of winning
    /// </summary>
    public List<Card> GetMostLikelyWinningCards(List<Card> knownCards, Suit trumpSuit, int topN = 5)
    {
        var probabilities = CalculateWinningCardProbabilities(knownCards, trumpSuit);
        return probabilities.Take(topN).Select(kvp => kvp.Key).ToList();
    }

    /// <summary>
    /// Find the best card to play from your hand based on winning probability
    /// </summary>
    /// <param name="myHand">Cards in your hand</param>
    /// <param name="cardsPlayed">Cards already played in previous tricks</param>
    /// <param name="currentTrick">Cards already played in current trick (if any)</param>
    /// <param name="trumpSuit">Trump suit (null if not decided yet)</param>
    /// <param name="mustFollowSuit">If true, must follow the lead suit if possible</param>
    /// <returns>Best card to play with its win probability</returns>
    public (Card bestCard, double probability) GetBestCardFromHand(
        List<Card> myHand,
        List<Card> cardsPlayed,
        List<Card> currentTrick,
        Suit? trumpSuit,
        bool mustFollowSuit = true)
    {
        if (myHand.Count == 0)
            return (null, 0.0);

        var playableCards = GetPlayableCards(myHand, currentTrick, mustFollowSuit);
        if (playableCards.Count == 0)
            playableCards = myHand; // Can play any card if can't follow suit

        Card bestCard = null;
        double bestProbability = -1.0;

        foreach (var card in playableCards)
        {
            double winProbability;

            if (trumpSuit.HasValue)
            {
                // Trump suit is known - calculate normally
                winProbability = CalculateCardWinProbabilityInContext(
                    card, myHand, cardsPlayed, currentTrick, trumpSuit.Value);
            }
            else
            {
                // Trump suit unknown - calculate average across all possible trump suits
                winProbability = CalculateCardWinProbabilityNoTrump(
                    card, myHand, cardsPlayed, currentTrick);
            }

            if (winProbability > bestProbability)
            {
                bestProbability = winProbability;
                bestCard = card;
            }
        }

        return (bestCard, bestProbability);
    }

    /// <summary>
    /// Get cards that can legally be played from hand
    /// </summary>
    private List<Card> GetPlayableCards(List<Card> hand, List<Card> currentTrick, bool mustFollowSuit)
    {
        if (currentTrick.Count == 0 || !mustFollowSuit)
            return hand.ToList();

        var leadSuit = currentTrick[0].Suit;
        var cardsOfLeadSuit = hand.Where(c => c.Suit == leadSuit).ToList();

        // Debug output
        Console.WriteLine($"DEBUG: Lead suit is {leadSuit}");
        Console.WriteLine($"DEBUG: Cards of lead suit in hand: {string.Join(", ", cardsOfLeadSuit)}");

        return cardsOfLeadSuit.Count > 0 ? cardsOfLeadSuit : hand.ToList();
    }

    /// <summary>
    /// Find the best card to play from your hand based on winning probability
    /// INCLUDING PARTNERSHIP STRATEGY
    /// </summary>
    /// <param name="myHand">Cards in your hand</param>
    /// <param name="cardsPlayed">Cards already played in previous tricks</param>
    /// <param name="currentTrick">Cards already played in current trick (if any)</param>
    /// <param name="trumpSuit">Trump suit (null if not decided yet)</param>
    /// <param name="myPosition">Your position (0=lead, 1=second, 2=third, 3=fourth)</param>
    /// <param name="partnerPosition">Partner's position</param>
    /// <param name="mustFollowSuit">If true, must follow the lead suit if possible</param>
    /// <returns>Best card to play with its win probability</returns>
    public (Card bestCard, double probability, string strategy) GetBestCardFromHandWithPartner(
        List<Card> myHand,
        List<Card> cardsPlayed,
        List<Card> currentTrick,
        Suit? trumpSuit,
        int myPosition,
        int partnerPosition,
        bool mustFollowSuit = true)
    {
        if (myHand.Count == 0)
            return (null, 0.0, "No cards to play");

        var playableCards = GetPlayableCards(myHand, currentTrick, mustFollowSuit);
        if (playableCards.Count == 0)
            playableCards = myHand; // Can play any card if can't follow suit

        Card bestCard = null;
        double bestProbability = -1.0;
        string bestStrategy = "";

        // Determine partnership strategy based on current trick state
        var partnershipStrategy = AnalyzePartnershipSituation(currentTrick, myPosition, partnerPosition, trumpSuit);

        foreach (var card in playableCards)
        {
            var (winProbability, strategy) = CalculateCardWinProbabilityWithPartnership(
                card, myHand, cardsPlayed, currentTrick, trumpSuit, myPosition, partnerPosition);

            if (winProbability > bestProbability)
            {
                bestProbability = winProbability;
                bestCard = card;
                bestStrategy = strategy;
            }
        }

        return (bestCard, bestProbability, bestStrategy);
    }

    /// <summary>
    /// Analyze the current partnership situation
    /// </summary>
    private string AnalyzePartnershipSituation(List<Card> currentTrick, int myPosition, int partnerPosition, Suit? trumpSuit)
    {
        if (currentTrick.Count == 0)
            return "Leading - set the tempo";

        bool partnerHasPlayed = partnerPosition < myPosition && partnerPosition < currentTrick.Count;
        bool partnerWinning = false;

        if (partnerHasPlayed && trumpSuit.HasValue)
        {
            var partnerCard = currentTrick[partnerPosition];
            var leadSuit = currentTrick[0].Suit;

            // Check if partner is currently winning the trick
            partnerWinning = IsCardCurrentlyWinning(partnerCard, currentTrick, leadSuit, trumpSuit.Value);
        }

        if (partnerWinning)
            return "Partner winning - support or discard";
        else if (partnerHasPlayed)
            return "Partner losing - try to win";
        else
            return "Partner plays after you - set up or win";
    }

    /// <summary>
    /// Check if a specific card is currently winning the trick
    /// </summary>
    private bool IsCardCurrentlyWinning(Card card, List<Card> trickSoFar, Suit leadSuit, Suit trumpSuit)
    {
        Card currentWinner = trickSoFar[0];

        foreach (var trickCard in trickSoFar)
        {
            if (IsStrongerCard(trickCard, currentWinner, leadSuit, trumpSuit))
            {
                currentWinner = trickCard;
            }
        }

        return currentWinner.Equals(card);
    }

    /// <summary>
    /// Calculate win probability considering partnership dynamics
    /// </summary>
    private (double probability, string strategy) CalculateCardWinProbabilityWithPartnership(
        Card targetCard,
        List<Card> myHand,
        List<Card> cardsPlayed,
        List<Card> currentTrick,
        Suit? trumpSuit,
        int myPosition,
        int partnerPosition)
    {
        if (!trumpSuit.HasValue)
        {
            double avgProb = CalculateCardWinProbabilityNoTrump(targetCard, myHand, cardsPlayed, currentTrick);
            return (avgProb, "No trump decided yet");
        }

        // Check partnership situation
        bool partnerHasPlayed = partnerPosition < myPosition && partnerPosition < currentTrick.Count;
        bool partnerWinning = false;

        if (partnerHasPlayed)
        {
            var partnerCard = currentTrick[partnerPosition];
            var leadSuit = currentTrick[0].Suit;
            partnerWinning = IsCardCurrentlyWinning(partnerCard, currentTrick, leadSuit, trumpSuit.Value);
        }

        double baseWinProbability = CalculateCardWinProbabilityInContext(
            targetCard, myHand, cardsPlayed, currentTrick, trumpSuit.Value);

        // Adjust strategy based on partnership
        if (partnerWinning)
        {
            // Partner is winning - prefer to discard weak cards
            bool isWeakCard = GetCardOverallStrength(targetCard, trumpSuit.Value) < 3;
            if (isWeakCard)
                return (0.9, "Partner winning - discard weak card");
            else
                return (baseWinProbability * 0.3, "Partner winning - save strong card");
        }
        else if (partnerHasPlayed)
        {
            // Partner played but losing - try to win the trick
            return (baseWinProbability * 1.2, "Partner losing - try to win");
        }
        else if (partnerPosition > myPosition)
        {
            // Partner plays after you
            bool isSetupCard = GetCardOverallStrength(targetCard, trumpSuit.Value) >= 6;
            if (isSetupCard)
                return (baseWinProbability * 0.8, "Set up trick for partner");
            else
                return (baseWinProbability, "Normal play - partner can support");
        }

        return (baseWinProbability, "Individual play");
    }

    /// <summary>
    /// Get overall card strength (1-8 scale)
    /// </summary>
    private int GetCardOverallStrength(Card card, Suit trumpSuit)
    {
        if (card.Suit == trumpSuit)
            return GetTrumpCardStrength(card.Rank);
        else
            return GetNonTrumpCardStrength(card.Rank);
    }
    private double CalculateCardWinProbabilityNoTrump(
        Card targetCard,
        List<Card> myHand,
        List<Card> cardsPlayed,
        List<Card> currentTrick)
    {
        // Calculate average probability across all possible trump suits
        var allSuits = Enum.GetValues<Suit>();
        double totalProbability = 0.0;

        foreach (Suit possibleTrump in allSuits)
        {
            double prob = CalculateCardWinProbabilityInContext(
                targetCard, myHand, cardsPlayed, currentTrick, possibleTrump);
            totalProbability += prob;
        }

        return totalProbability / allSuits.Length;
    }

    /// <summary>
    /// Calculate which suit would be best as trump for your hand
    /// </summary>
    public (Suit bestTrumpSuit, double advantage) GetBestTrumpSuit(List<Card> myHand, List<Card> cardsPlayed)
    {
        var allSuits = Enum.GetValues<Suit>();
        Suit bestSuit = allSuits[0];
        double bestAdvantage = 0.0;

        foreach (Suit suit in allSuits)
        {
            double handStrength = CalculateHandStrengthWithTrump(myHand, cardsPlayed, suit);

            if (handStrength > bestAdvantage)
            {
                bestAdvantage = handStrength;
                bestSuit = suit;
            }
        }

        return (bestSuit, bestAdvantage);
    }

    /// <summary>
    /// Calculate overall hand strength if a specific suit is trump
    /// </summary>
    private double CalculateHandStrengthWithTrump(List<Card> myHand, List<Card> cardsPlayed, Suit trumpSuit)
    {
        double totalStrength = 0.0;

        foreach (var card in myHand)
        {
            // Trump cards get bonus strength
            if (card.Suit == trumpSuit)
            {
                totalStrength += GetTrumpCardStrength(card.Rank) * 2.0; // Trump bonus
            }
            else
            {
                totalStrength += GetNonTrumpCardStrength(card.Rank);
            }
        }

        // Bonus for having multiple trump cards
        int trumpCount = myHand.Count(c => c.Suit == trumpSuit);
        if (trumpCount >= 3)
            totalStrength += trumpCount * 0.5; // Bonus for trump length

        return totalStrength;
    }
    private double CalculateCardWinProbabilityInContext(
        Card targetCard,
        List<Card> myHand,
        List<Card> cardsPlayed,
        List<Card> currentTrick,
        Suit trumpSuit)
    {
        var allKnownCards = cardsPlayed.Concat(myHand).Concat(currentTrick).Distinct().ToList();
        var remainingCards = allCards.Except(allKnownCards).ToList();

        int wins = 0;
        int totalSimulations = 5000;
        var random = new Random();

        for (int sim = 0; sim < totalSimulations; sim++)
        {
            // Create a simulated trick
            var simulatedTrick = new List<Card>(currentTrick) { targetCard };

            // Fill remaining positions with random cards from opponents
            var shuffledRemaining = remainingCards.OrderBy(x => random.Next()).ToList();
            int cardIndex = 0;

            while (simulatedTrick.Count < 4 && cardIndex < shuffledRemaining.Count)
            {
                simulatedTrick.Add(shuffledRemaining[cardIndex]);
                cardIndex++;
            }

            if (simulatedTrick.Count == 4)
            {
                var leadSuit = simulatedTrick[0].Suit;
                if (IsWinningCard(targetCard, simulatedTrick, trumpSuit))
                {
                    wins++;
                }
            }
        }

        return totalSimulations > 0 ? (double)wins / totalSimulations : 0.0;
    }

    /// <summary>
    /// Analyze your entire hand and rank cards by winning potential
    /// </summary>
    public List<(Card card, double probability, string recommendation)> AnalyzeHand(
        List<Card> myHand,
        List<Card> cardsPlayed,
        Suit? trumpSuit)
    {
        var analysis = new List<(Card, double, string)>();

        foreach (var card in myHand)
        {
            double probability;

            if (trumpSuit.HasValue)
            {
                probability = CalculateCardWinProbabilityInContext(
                    card, myHand, cardsPlayed, new List<Card>(), trumpSuit.Value);
            }
            else
            {
                probability = CalculateCardWinProbabilityNoTrump(
                    card, myHand, cardsPlayed, new List<Card>());
            }

            string recommendation = GetCardRecommendation(card, probability, trumpSuit);
            analysis.Add((card, probability, recommendation));
        }

        return analysis.OrderByDescending(a => a.Item2).ToList();
    }

    private string GetCardRecommendation(Card card, double probability, Suit? trumpSuit)
    {
        if (trumpSuit.HasValue && card.Suit == trumpSuit.Value)
        {
            if (card.Rank == Rank.Jack) return "Strongest trump - save for critical moments";
            if (card.Rank == Rank.Nine) return "Second strongest trump - very powerful";
            if (probability > 0.7) return "Strong trump card";
            return "Moderate trump card";
        }
        else if (!trumpSuit.HasValue)
        {
            // Trump not decided yet - give general advice
            if (card.Rank == Rank.Jack) return "Potential trump Jack - very valuable";
            if (card.Rank == Rank.Nine) return "Potential trump Nine - valuable";
            if (probability > 0.5) return "Generally strong card";
            if (probability > 0.3) return "Moderate card - situational";
            return "Weak card - consider discarding";
        }
        else
        {
            if (probability > 0.6) return "Strong non-trump - good for winning tricks";
            if (probability > 0.3) return "Moderate card - situational value";
            return "Weak card - consider playing early";
        }
    }
}