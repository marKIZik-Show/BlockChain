public class TransactionService
{
    public Transaction CreateTransaction(string from, string to, decimal amount, Wallet wallet, decimal fee = 0)
    {
        var tx = new Transaction(from, to, amount, wallet.PublicKey, fee);
        tx.Signature = wallet.SignTransaction(tx.GetDataToSign());
        var validationResult = ValidateTransaction(tx);
        if (!validationResult.IsValid)
        {
            throw new InvalidOperationException(validationResult.ErrorMessage);
        }   
        return tx;
    }

    public (bool IsValid, string ErrorMessage) ValidateTransaction(Transaction transaction)
    {
        if (string.IsNullOrWhiteSpace(transaction.From))
        {
            return (false, "Sender address cannot be empty.");
        }
        if (!WalletService.IsValidAddress(transaction.From))
        {
            return (false, "Invalid sender address.");
        }

        if (string.IsNullOrWhiteSpace(transaction.To))
        {
            return (false, "Recipient address cannot be empty.");
        }
        if (!WalletService.IsValidAddress(transaction.To))
        {
            return (false, "Invalid recipient address.");
        }
        if (transaction.Amount <= 0)
        {
            return (false, "Transaction amount must be greater than zero.");
        }
        if (transaction.Fee < 0)
        {
            return (false, "Transaction fee cannot be negative.");
        }
        if (transaction.Amount + transaction.Fee > decimal.MaxValue)
        {
            return (false, "Total transaction amount (amount + fee) must be less than or equal to the maximum decimal value.");
        }
    
        if (transaction.PublicKey is not { Length: > 0 } publicKey)
        {
            return (false, "Public key is required for transaction validation.");
        }
        if (transaction.Signature == null || transaction.Signature.Length == 0)
        {
            return (false, "Transaction signature is required for validation.");
        }
        if (!new WalletService().VerifyTransaction(transaction.GetDataToSign(), transaction.Signature, publicKey))
        {
            return (false, "Invalid transaction signature.");
        }
        if (new WalletService().GetAddress(publicKey) != transaction.From)
{
    return (false, "Public key does not match sender.");
}

        return (true, string.Empty);
    }

    public (bool IsValid, string ErrorMessage) ValidateBalance(Transaction transaction, List<Block> blockchain, List<Transaction>? pendingTransactions = null)
    {
        if (transaction.IsCoinbase)
        {
            return (true, string.Empty);
        }
        if (!new BalanceService().HasSufficientBalance(
            transaction.From,
            transaction.Amount + transaction.Fee,
            blockchain,
            pendingTransactions,
            transaction.Id))
        {
            return (false, "Insufficient balance for the transaction.");
        }

        var validationResult = ValidateTransaction(transaction);
        if (!validationResult.IsValid)
        {
            return validationResult;
        }

        return (true, string.Empty);
    }
}