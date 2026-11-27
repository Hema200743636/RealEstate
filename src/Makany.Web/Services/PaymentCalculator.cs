using Makany.Domain.Enums;
using Makany.Web.ViewModels.Units;

namespace Makany.Web.Services;

public interface IPaymentCalculator
{
    CalculatorResult Calculate(CalculatorInput input);
}

/// <summary>
/// Payment calculator (FR-20). Informational only: it creates no financial commitment (BR-13).
/// With an interest rate of 0 the installment is simply the financed amount split over the periods.
/// </summary>
public class PaymentCalculator : IPaymentCalculator
{
    public CalculatorResult Calculate(CalculatorInput input)
    {
        var periodsPerYear = input.Frequency switch
        {
            InstallmentFrequency.Monthly => 12,
            InstallmentFrequency.Quarterly => 4,
            _ => 1
        };

        var price = Math.Max(0, input.Price);
        var downPercent = Math.Clamp(input.DownPaymentPercent, 0, 100);
        var downPayment = Math.Round(price * downPercent / 100m, 2);
        var financed = Math.Max(0, price - downPayment);
        var numberOfInstallments = Math.Max(1, input.Years * periodsPerYear);
        var ratePerPeriod = input.AnnualInterestRate / 100m / periodsPerYear;

        decimal installment;
        if (ratePerPeriod <= 0)
        {
            installment = Math.Round(financed / numberOfInstallments, 2);
        }
        else
        {
            var factor = (decimal)Math.Pow((double)(1 + ratePerPeriod), numberOfInstallments);
            installment = Math.Round(financed * ratePerPeriod * factor / (factor - 1), 2);
        }

        var totalPaid = downPayment + installment * numberOfInstallments;

        return new CalculatorResult
        {
            Price = price,
            DownPayment = downPayment,
            FinancedAmount = financed,
            InstallmentAmount = installment,
            NumberOfInstallments = numberOfInstallments,
            Frequency = input.Frequency,
            TotalPaid = Math.Round(totalPaid, 2),
            RemainingBalance = Math.Round(totalPaid - downPayment, 2),
            AnnualInterestRate = input.AnnualInterestRate
        };
    }
}
