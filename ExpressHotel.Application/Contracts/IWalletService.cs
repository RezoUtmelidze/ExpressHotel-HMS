using System;
using System.Collections.Generic;
using System.Text;

namespace ExpressHotel.Application.Contracts
{
    public interface IWalletService
    {
        Task<bool> IsOverBudgetOfUserAsync(string userId, decimal amount);
        Task FillUserBallanceAsync(string userId, decimal amount);
    }
}
