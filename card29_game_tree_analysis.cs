using System;
using System.Collections.Generic;
using System.Linq;

// Enhanced Card 29 Calculator with Game Tree Analysis
public class EnhancedCard29Calculator
{
    private static readonly Rank[] GameRanks = { Rank.Jack, Rank.Nine, Rank.Ace, Rank.Ten, Rank.King, Rank.Queen, Rank.Seven, Rank.Eight };
    private List<Card> allCards;
    
    public EnhancedCard29Calculator()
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
    /// Game state representing the current situation
    /// </summary>
    public class GameState
    {
        public List<Card> MyHand { get; set; }
        public List<Card> CardsPlayed { get; set; }
        public List<Card> CurrentTrick { get; set; }
        public Suit TrumpSuit { get; set; }
        public int MyPosition { get; set; } // 0=lead, 1=second, 2=third, 3=fourth
        public int PartnerPosition { get; set; }
        public List<List<Card>> EstimatedOpponentHands { get; set; }
        
        public GameState()
        {
            MyHand = new List<Card>();
            CardsPlayed = new List<Card>();
            CurrentTrick = new List<Card>();
            EstimatedOpponentHands = new List<List<Card>>();
        }
    }

    /// <summary>
    /// Enhanced best card calculation with game tree analysis
    /// </summary>
    public (Card bestCard, double probability, string strategy, GameTreeAnalysis analysis) GetBestCardWithGameTree(GameState gameState)
    {
        var playableCards = GetPlayableCards(gameState.MyHand, gameState.CurrentTrick, true);
        
        Card bestCard = null;
        double bestProbability = -1.0;
        string bestStrategy = "";
        GameTreeAnalysis bestAnalysis = null;

        foreach (var card in playableCards)
        {
            var analysis = AnalyzeCardWithGameTree(card, gameState);
            
            if (analysis.OverallScore > bestProbability)
            {
                bestProbability = analysis.OverallScore;
                bestCard = card;
                bestStrategy = analysis.RecommendedStrategy;
                bestAnalysis = analysis;
            }
        }

        return (bestCard, bestProbability, bestStrategy, bestAnalysis);
    }

    /// <summary>
    /// Comprehensive game tree analysis for a specific card
    /// </summary>
    private GameTreeAnalysis AnalyzeCardWithGameTree(Card targetCard, GameState gameState)
    {
        var analysis = new GameTreeAnalysis();
        
        // Step 1: Generate realistic opponent hand distributions
        var possibleDistributions = GenerateRealisticHandDistributions(gameState);
        
        // Step 2: For each distribution, simulate strategic play
        double totalScore = 0.0;
        int scenarios = 0;
        
        foreach (var distribution in possibleDistributions.Take(500)) // Limit for performance
        {
            var scenarioScore = SimulateStrategicPlay(targetCard, gameState, distribution);
            totalScore += scenarioScore;
            scenarios++;
        }
        
        analysis.WinProbability = scenarios > 0 ? totalScore / scenarios : 0.0;
        
        // Step 3: Analyze strategic factors
        analysis.PositionAdvantage = CalculatePositionAdvantage(targetCard, gameState);
        analysis.PartnershipValue = CalculatePartnershipValue(targetCard, gameState);
        analysis.CardStrength = GetCardStrength(targetCard, gameState.TrumpSuit);
        
        // Step 4: Calculate overall score combining all factors
        analysis.OverallScore = CombineStrategicFactors(analysis);
        analysis.RecommendedStrategy = DetermineStrategy(analysis, gameState);
        
        return analysis;
    }

    /// <summary>
    /// Generate realistic opponent hand distributions based on known information
    /// </summary>
    private List<OpponentHandDistribution> GenerateRealisticHandDistributions(GameState gameState)
    {
        var distributions = new List<OpponentHandDistribution>();
        var allKnownCards = gameState.MyHand.Concat(gameState.CardsPlayed).Concat(gameState.CurrentTrick).ToList();
        var remainingCards = allCards.Except(allKnownCards).ToList();
        
        // Calculate remaining cards per opponent
        int totalOpponents = 3;
        int cardsPerOpponent = remainingCards.Count / totalOpponents;
        
        // Generate multiple realistic distributions
        var random = new Random(42); // Fixed seed for reproducibility
        for (int i = 0; i < 1000; i++)
        {
            var shuffled = remainingCards.OrderBy(x => random.Next()).ToList();
            var distribution = new OpponentHandDistribution();
            
            // Distribute cards among opponents
            for (int opponent = 0; opponent < totalOpponents; opponent++)
            {
                var hand = new List<Card>();
                int startIndex = opponent * cardsPerOpponent;
                int endIndex = Math.Min(startIndex + cardsPerOpponent, shuffled.Count);
                
                for (int j = startIndex; j < endIndex; j++)
                {
                    hand.Add(shuffled[j]);
                }
                distribution.OpponentHands.Add(hand);
            }
            
            // Only keep distributions that make sense given the current trick
            if (IsDistributionValid(distribution, gameState))
            {
                distributions.Add(distribution);
            }
        }
        
        return distributions;
    }

    /// <summary>
    /// Check if opponent distribution is valid given current trick context
    /// </summary>
    private bool IsDistributionValid(OpponentHandDistribution distribution, GameState gameState)
    {
        if (gameState.CurrentTrick.Count == 0) return true; // No constraints if leading
        
        var leadSuit = gameState.CurrentTrick[0].Suit;
        
        // Check each opponent who has already played
        for (int i = 0; i < gameState.CurrentTrick.Count - 1; i++)
        {
            var playedCard = gameState.CurrentTrick[i + 1]; // +1 because first card is lead
            var opponentHand = distribution.OpponentHands[i];
            
            // If opponent didn't follow suit, they must not have that suit
            if (playedCard.Suit != leadSuit)
            {
                if (opponentHand.Any(c => c.Suit == leadSuit))
                    return false; // Invalid: they had the suit but didn't play it
            }
        }
        
        return true;
    }

    /// <summary>
    /// Simulate how opponents would strategically play given their hands
    /// </summary>
    private double SimulateStrategicPlay(Card myCard, GameState gameState, OpponentHandDistribution distribution)
    {
        var simulatedTrick = new List<Card>(gameState.CurrentTrick);
        
        // Add my card at the appropriate position
        if (gameState.MyPosition < simulatedTrick.Count)
        {
            simulatedTrick.Insert(gameState.MyPosition, myCard);
        }
        else
        {
            simulatedTrick.Add(myCard);
        }
        
        var leadSuit = simulatedTrick[0].Suit;
        
        // Simulate remaining opponents playing strategically
        for (int pos = simulatedTrick.Count; pos < 4; pos++)
        {
            if (pos == gameState.MyPosition) continue; // Skip my position
            if (pos == gameState.PartnerPosition)
            {
                // Partner plays strategically for the team
                var partnerCard = ChoosePartnerCard(distribution.OpponentHands[GetOpponentIndex(pos)], 
                    simulatedTrick, gameState.TrumpSuit, leadSuit);
                simulatedTrick.Add(partnerCard);
            }
            else
            {
                // Opponent plays strategically against us
                var opponentCard = ChooseOpponentCard(distribution.OpponentHands[GetOpponentIndex(pos)], 
                    simulatedTrick, gameState.TrumpSuit, leadSuit);
                simulatedTrick.Add(opponentCard);
            }
        }
        
        // Determine trick winner and return score
        return CalculateTrickValue(myCard, simulatedTrick, gameState);
    }

    /// <summary>
    /// How an opponent would strategically choose a card to play
    /// </summary>
    private Card ChooseOpponentCard(List<Card> opponentHand, List<Card> trickSoFar, Suit trumpSuit, Suit leadSuit)
    {
        var playableCards = GetPlayableCardsFromHand(opponentHand, leadSuit);
        
        if (playableCards.Count == 0) return opponentHand[0]; // Shouldn't happen
        if (playableCards.Count == 1) return playableCards[0];
        
        var currentWinner = GetTrickWinner(trickSoFar, leadSuit, trumpSuit);
        bool weAreWinning = IsMyTeamCard(currentWinner, trickSoFar);
        
        if (weAreWinning)
        {
            // We're winning, opponent tries to beat us or discards weak card
            var beatingCards = playableCards.Where(c => IsStrongerCard(c, currentWinner, leadSuit, trumpSuit)).ToList();
            
            if (beatingCards.Count > 0)
            {
                // Play weakest card that beats current winner
                return beatingCards.OrderBy(c => GetCardStrength(c, trumpSuit)).First();
            }
            else
            {
                // Can't beat, discard weakest card
                return playableCards.OrderBy(c => GetCardStrength(c, trumpSuit)).First();
            }
        }
        else
        {
            // Opponent is winning, they discard weak card to preserve strength
            return playableCards.OrderBy(c => GetCardStrength(c, trumpSuit)).First();
        }
    }

    /// <summary>
    /// How partner would strategically choose a card to play
    /// </summary>
    private Card ChoosePartnerCard(List<Card> partnerHand, List<Card> trickSoFar, Suit trumpSuit, Suit leadSuit)
    {
        var playableCards = GetPlayableCardsFromHand(partnerHand, leadSuit);
        
        if (playableCards.Count == 0) return partnerHand[0];
        if (playableCards.Count == 1) return playableCards[0];
        
        var currentWinner = GetTrickWinner(trickSoFar, leadSuit, trumpSuit);
        bool weAreWinning = IsMyTeamCard(currentWinner, trickSoFar);
        
        if (weAreWinning)
        {
            // We're already winning, partner discards weakest card
            return playableCards.OrderBy(c => GetCardStrength(c, trumpSuit)).First();
        }
        else
        {
            // We're losing, partner tries to win with weakest winning card
            var winningCards = playableCards.Where(c => IsStrongerCard(c, currentWinner, leadSuit, trumpSuit)).ToList();
            
            if (winningCards.Count > 0)
            {
                return winningCards.OrderBy(c => GetCardStrength(c, trumpSuit)).First();
            }
            else
            {
                // Can't win, discard weakest
                return playableCards.OrderBy(c => GetCardStrength(c, trumpSuit)).First();
            }
        }
    }

    /// <summary>
    /// Get playable cards from a hand given the lead suit
    /// </summary>
    private List<Card> GetPlayableCardsFromHand(List<Card> hand, Suit leadSuit)
    {
        var suitCards = hand.Where(c => c.Suit == leadSuit).ToList();
        return suitCards.Count > 0 ? suitCards : hand.ToList();
    }

    /// <summary>
    /// Calculate strategic value of position in the trick
    /// </summary>
    private double CalculatePositionAdvantage(Card targetCard, GameState gameState)
    {
        switch (gameState.MyPosition)
        {
            case 0: // Leading
                return GetCardStrength(targetCard, gameState.TrumpSuit) / 8.0 * 0.8; // Leaders need strong cards
                
            case 1: // Second position
                if (gameState.CurrentTrick.Count > 0)
                {
                    var leadCard = gameState.CurrentTrick[0];
                    if (IsStrongerCard(targetCard, leadCard, leadCard.Suit, gameState.TrumpSuit))
                        return 0.9; // Good position to take control
                    else
                        return 0.4; // Weak card in second position
                }
                return 0.6;
                
            case 2: // Third position  
                return 0.7; // Good information, can play strategically
                
            case 3: // Fourth position
                return 0.9; // Best position, full information
                
            default:
                return 0.5;
        }
    }

    /// <summary>
    /// Calculate partnership strategic value
    /// </summary>
    private double CalculatePartnershipValue(Card targetCard, GameState gameState)
    {
        if (gameState.CurrentTrick.Count == 0) return 0.5; // No partner context yet
        
        bool partnerHasPlayed = gameState.PartnerPosition < gameState.MyPosition && 
                               gameState.PartnerPosition < gameState.CurrentTrick.Count;
        
        if (!partnerHasPlayed) return 0.5; // Partner hasn't played yet
        
        var partnerCard = gameState.CurrentTrick[gameState.PartnerPosition];
        var leadSuit = gameState.CurrentTrick[0].Suit;
        bool partnerWinning = IsCardCurrentlyWinning(partnerCard, gameState.CurrentTrick, leadSuit, gameState.TrumpSuit);
        
        if (partnerWinning)
        {
            // Partner is winning - value weak cards higher (for discarding)
            int cardStrength = GetCardStrength(targetCard, gameState.TrumpSuit);
            return cardStrength <= 3 ? 0.9 : 0.2; // Prefer weak cards when partner wins
        }
        else
        {
            // Partner is losing - value strong cards higher  
            int cardStrength = GetCardStrength(targetCard, gameState.TrumpSuit);
            return cardStrength >= 6 ? 0.9 : 0.3; // Prefer strong cards when partner loses
        }
    }

    /// <summary>
    /// Combine all strategic factors into overall score
    /// </summary>
    private double CombineStrategicFactors(GameTreeAnalysis analysis)
    {
        // Weighted combination of factors
        return (analysis.WinProbability * 0.4) +           // 40% - actual win probability
               (analysis.PositionAdvantage * 0.25) +       // 25% - positional advantage  
               (analysis.PartnershipValue * 0.25) +        // 25% - partnership strategy
               (analysis.CardStrength / 8.0 * 0.1);        // 10% - raw card strength
    }

    /// <summary>
    /// Determine recommended strategy based on analysis
    /// </summary>
    private string DetermineStrategy(GameTreeAnalysis analysis, GameState gameState)
    {
        if (analysis.PartnershipValue > 0.8)
            return "Partnership strategy - support partner";
        else if (analysis.WinProbability > 0.7)
            return "High win probability - aggressive play";
        else if (analysis.PositionAdvantage > 0.8)
            return "Positional advantage - strategic control";
        else if (analysis.CardStrength >= 7)
            return "Strong card - save for better opportunity";
        else
            return "Moderate play - standard strategy";
    }

    // Helper classes and methods
    public class OpponentHandDistribution
    {
        public List<List<Card>> OpponentHands { get; set; } = new List<List<Card>>();
    }

    public class GameTreeAnalysis
    {
        public double WinProbability { get; set; }
        public double PositionAdvantage { get; set; }
        public double PartnershipValue { get; set; }
        public int CardStrength { get; set; }
        public double OverallScore { get; set; }
        public string RecommendedStrategy { get; set; }
    }

    // Utility methods (implement these based on your existing logic)
    private List<Card> GetPlayableCards(List<Card> hand, List<Card> currentTrick, bool mustFollowSuit)
    {
        if (currentTrick.Count == 0 || !mustFollowSuit)
            return hand.ToList();

        var leadSuit = currentTrick[0].Suit;
        var cardsOfLeadSuit = hand.Where(c => c.Suit == leadSuit).ToList();
        return cardsOfLeadSuit.Count > 0 ? cardsOfLeadSuit : hand.ToList();
    }

    private int GetCardStrength(Card card, Suit trumpSuit)
    {
        if (card.Suit == trumpSuit)
            return GetTrumpCardStrength(card.Rank);
        else
            return GetNonTrumpCardStrength(card.Rank);
    }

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

    private bool IsStrongerCard(Card card1, Card card2, Suit leadSuit, Suit trumpSuit)
    {
        bool card1IsTrump = card1.Suit == trumpSuit;
        bool card2IsTrump = card2.Suit == trumpSuit;

        if (card1IsTrump && !card2IsTrump) return true;
        if (!card1IsTrump && card2IsTrump) return false;

        if (card1IsTrump && card2IsTrump)
        {
            return GetTrumpCardStrength(card1.Rank) > GetTrumpCardStrength(card2.Rank);
        }

        bool card1FollowsSuit = card1.Suit == leadSuit;
        bool card2FollowsSuit = card2.Suit == leadSuit;

        if (card1FollowsSuit && !card2FollowsSuit) return true;
        if (!card1FollowsSuit && card2FollowsSuit) return false;

        if (card1FollowsSuit && card2FollowsSuit)
        {
            return GetNonTrumpCardStrength(card1.Rank) > GetNonTrumpCardStrength(card2.Rank);
        }

        return false;
    }

    private Card GetTrickWinner(List<Card> trick, Suit leadSuit, Suit trumpSuit)
    {
        if (trick.Count == 0) return null;
        
        Card winner = trick[0];
        foreach (var card in trick.Skip(1))
        {
            if (IsStrongerCard(card, winner, leadSuit, trumpSuit))
                winner = card;
        }
        return winner;
    }

    private bool IsMyTeamCard(Card card, List<Card> trick)
    {
        // This would need to be implemented based on your game state
        // For now, assume positions 0,2 are one team and 1,3 are another
        int cardPosition = trick.IndexOf(card);
        return cardPosition == 0 || cardPosition == 2; // Simplified assumption
    }

    private bool IsCardCurrentlyWinning(Card card, List<Card> trickSoFar, Suit leadSuit, Suit trumpSuit)
    {
        return GetTrickWinner(trickSoFar, leadSuit, trumpSuit)?.Equals(card) == true;
    }

    private int GetOpponentIndex(int position)
    {
        // Convert position to opponent index (this would depend on your numbering scheme)
        return position > 0 ? position - 1 : 0;
    }

    private double CalculateTrickValue(Card myCard, List<Card> trick, GameState gameState)
    {
        var winner = GetTrickWinner(trick, trick[0].Suit, gameState.TrumpSuit);
        
        if (winner?.Equals(myCard) == true)
            return 1.0; // I won the trick
        else if (IsMyTeamCard(winner, trick))
            return 0.8; // My partner won
        else
            return 0.0; // Opponents won
    }
}

// Usage example
public class EnhancedCard29Example
{
    public static void DemonstrateGameTreeAnalysis()
    {
        var calculator = new EnhancedCard29Calculator();
        
        var gameState = new EnhancedCard29Calculator.GameState
        {
            MyHand = new List<Card>
            {
                new Card(Suit.Hearts, Rank.Jack),
                new Card(Suit.Spades, Rank.Ace),
                new Card(Suit.Diamonds, Rank.King),
                new Card(Suit.Clubs, Rank.Ten)
            },
            CardsPlayed = new List<Card>
            {
                new Card(Suit.Hearts, Rank.Nine),
                new Card(Suit.Spades, Rank.King)
            },
            CurrentTrick = new List<Card>
            {
                new Card(Suit.Spades, Rank.Queen) // Opponent led Queen of Spades
            },
            TrumpSuit = Suit.Hearts,
            MyPosition = 1, // Second to play
            PartnerPosition = 3 // Partner plays last
        };
        
        var (bestCard, probability, strategy, analysis) = calculator.GetBestCardWithGameTree(gameState);
        
        Console.WriteLine($"=== ENHANCED CARD 29 ANALYSIS ===");
        Console.WriteLine($"Best Card: {bestCard}");
        Console.WriteLine($"Overall Score: {probability:P1}");
        Console.WriteLine($"Strategy: {strategy}");
        Console.WriteLine($"Win Probability: {analysis.WinProbability:P1}");
        Console.WriteLine($"Position Advantage: {analysis.PositionAdvantage:P1}");
        Console.WriteLine($"Partnership Value: {analysis.PartnershipValue:P1}");
        Console.WriteLine($"Card Strength: {analysis.CardStrength}/8");
    }
}