using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>Holds seven days, cached totals, and interactive weekly budgeting operations.</summary>
public class Week
{
    private readonly List<Day> days = new List<Day>(7);
    private readonly Budget planned = new Budget(0);
    private readonly Budget spent = new Budget(0);
    private string name = "Week 01";
    private bool planComplete;

    /// <summary>Creates Monday through Sunday and initializes the planned total.</summary>
    public Week()
    {
        SetupDays();
        SetTotalBudget();
    }

    /// <summary>Creates a named week, initializes its days, and invokes the original total calculations.</summary>
    public Week(string name)
    {
        this.name = name;
        SetupDays();
        SetTotalBudget();
        SetSpentTotal();
    }

    /// <summary>Appends the seven days in Monday-to-Sunday order.</summary>
    private void SetupDays()
    {
        foreach (string dayName in new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" })
            days.Add(new Day(dayName));
    }

    /// <summary>Returns the day at a zero-based index (Monday is 0); invalid indices throw.</summary>
    public Day GetDay(int i) => days[i];

    /// <summary>Returns the actual mutable day list, matching the Java API.</summary>
    public List<Day> GetDays() => days;

    /// <summary>Replaces the planned budget for the zero-based day index. The Budget reference is shared.</summary>
    public void SetDailyBudget(int day, Budget amount) => days[day].SetBudget(amount);

    /// <summary>Replaces the planned budget for the zero-based day index.</summary>
    public void SetDailyBudget(int day, int amount) => days[day].SetBudget(amount);

    /// <summary>Replaces the planned budget for the zero-based day index.</summary>
    public void SetDailyBudget(int day, double amount) => days[day].SetBudget(amount);

    /// <summary>Adds to the planned budget for the zero-based day index.</summary>
    public void AddDailyBudget(int day, Budget amount) => days[day].AddBudget(amount);

    /// <summary>Adds to the planned budget for the zero-based day index.</summary>
    public void AddDailyBudget(int day, int amount) => days[day].AddBudget(amount);

    /// <summary>Adds to the planned budget for the zero-based day index.</summary>
    public void AddDailyBudget(int day, double amount) => days[day].AddBudget(amount);

    /// <summary>Subtracts from the planned budget for the zero-based day index.</summary>
    public void SubDailyBudget(int day, Budget amount) => days[day].SubBudget(amount);

    /// <summary>Subtracts from the planned budget for the zero-based day index.</summary>
    public void SubDailyBudget(int day, int amount) => days[day].SubBudget(amount);

    /// <summary>Subtracts from the planned budget for the zero-based day index.</summary>
    public void SubDailyBudget(int day, double amount) => days[day].SubBudget(amount);

    /// <summary>Adds to recorded spending for the zero-based day index.</summary>
    public void AddDailySpent(int day, Budget amount) => days[day].AddSpent(amount);

    /// <summary>Adds to recorded spending for the zero-based day index.</summary>
    public void AddDailySpent(int day, int amount) => days[day].AddSpent(amount);

    /// <summary>Adds to recorded spending for the zero-based day index.</summary>
    public void AddDailySpent(int day, double amount) => days[day].AddSpent(amount);

    /// <summary>Returns the mutable spending budget for the zero-based day index.</summary>
    public Budget GetDailySpent(int day) => days[day].GetSpent();

    /// <summary>Returns the mutable planned budget for the zero-based day index.</summary>
    public Budget GetDailyBudget(int day) => days[day].GetPlannedBudget();

    /// <summary>Adds to daily spending, despite the original method name suggesting replacement.</summary>
    public void SetSpentDaily(int day, double amount) => days[day].AddSpent(amount);

    /// <summary>Parses a spent/planned record, adds its spending, and replaces the day's planned budget.</summary>
    /// <remarks>Missing fields or invalid invariant-culture numbers throw; extra fields are ignored.</remarks>
    public void SetSpentBudgetDaily(int day, string record)
    {
        string[] split = record.Split('/');
        double spentAmount = double.Parse(split[0], NumberStyles.Float, CultureInfo.InvariantCulture);
        double plannedAmount = double.Parse(split[1], NumberStyles.Float, CultureInfo.InvariantCulture);
        SetSpentDaily(day, spentAmount);
        SetDailyBudget(day, plannedAmount);
    }

    /// <summary>Retains the original calculation that adds spending into the planned total.</summary>
    /// <remarks>Source bug: this neither resets a total nor updates the spent field.</remarks>
    public void SetSpentTotal()
    {
        foreach (Day day in days)
            planned.Add(day.GetSpent());
    }

    /// <summary>Invokes the original spending calculation and returns the unchanged spending total.</summary>
    /// <remarks>The misspelling is retained for compatibility; the result stays zero in this application.</remarks>
    public Budget GetSepntTotal()
    {
        SetSpentTotal();
        return spent;
    }

    /// <summary>Resets and recalculates the planned total from all seven daily budgets.</summary>
    public void SetTotalBudget()
    {
        planned.SetAmount(0);
        foreach (Day day in days)
            planned.Add(day.GetPlannedBudget());
    }

    /// <summary>Recalculates and returns the actual mutable planned total.</summary>
    public Budget GetTotalBudget()
    {
        SetTotalBudget();
        return planned;
    }

    /// <summary>Replaces the week name without validating it.</summary>
    public void SetName(string name) => this.name = name;

    /// <summary>Returns the week name.</summary>
    public string GetName() => name;

    /// <summary>Reads a week and its seven days from a JSON file.</summary>
    /// <remarks>Each day is matched by its canonical name, so the JSON day order does not matter.</remarks>
    public void ReadData(string filePath)
    {
        string json = File.ReadAllText(filePath);
        WeekData? weekData = JsonSerializer.Deserialize<WeekData>(json);

        if (weekData is null || string.IsNullOrWhiteSpace(weekData.Name))
            throw new InvalidDataException("The JSON file does not contain a valid week.");

        if (weekData.Days is null || weekData.Days.Count != 7)
            throw new InvalidDataException("A week must contain exactly seven days.");

        Dictionary<string, DayData> dayDataByName = new Dictionary<string, DayData>(StringComparer.OrdinalIgnoreCase);
        foreach (DayData? dayData in weekData.Days)
        {
            if (dayData is null || string.IsNullOrWhiteSpace(dayData.Name))
                throw new InvalidDataException("Every week day must have a name.");

            if (!dayDataByName.TryAdd(dayData.Name, dayData))
                throw new InvalidDataException($"The week contains a duplicate day: {dayData.Name}.");
        }

        foreach (Day day in days)
        {
            if (!dayDataByName.TryGetValue(day.GetName(), out DayData? dayData))
                throw new InvalidDataException($"The week is missing {day.GetName()}.");

            if (dayData.Planned is null || dayData.Spent is null || dayData.PlannedMeal is null)
                throw new InvalidDataException($"The data for {day.GetName()} is incomplete.");

            day.SetBudget(dayData.Planned.Amount);
            day.SetSpent(dayData.Spent.Amount);
            day.SetMeal(dayData.PlannedMeal.Name, dayData.PlannedMeal.Cost,
                dayData.PlannedMeal.Ingredients,
                dayData.PlannedMeal.NutritionalInformation);
        }

        name = weekData.Name;
        planComplete = weekData.PlanComplete;
        SetTotalBudget();
    }

    private sealed class WeekData
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("planComplete")]
        public bool PlanComplete { get; set; }

        [JsonPropertyName("days")]
        public List<DayData>? Days { get; set; }
    }

    private sealed class DayData
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("planned")]
        public BudgetData? Planned { get; set; }

        [JsonPropertyName("spent")]
        public BudgetData? Spent { get; set; }

        [JsonPropertyName("plannedMeal")]
        public MealData? PlannedMeal { get; set; }
    }

    private sealed class BudgetData
    {
        [JsonPropertyName("amount")]
        public double Amount { get; set; }
    }

    private sealed class MealData
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("cost")]
        public double Cost { get; set; }

        [JsonPropertyName("ingredients")]
        public string Ingredients { get; set; } = "";

        [JsonPropertyName("nutritionalInformation")]
        public string NutritionalInformation { get; set; } = "";
    }

    /// <summary>Returns completion text using the original formatted-zero test.</summary>
    /// <remarks>Value comparison replaces Java reference comparison, but zero formats as 0.0, not 0.00.</remarks>
    public string Status()
    {
        if (!planComplete)
        {
            foreach (Day day in days)
                if (string.Equals(day.GetPlannedBudget().StringFormat(), "0.00", StringComparison.Ordinal))
                    return "Not completed";
        }
        return "Completed";
    }

    /// <summary>Prompts for seven integer budgets and adds this week to the plan when confirmed.</summary>
    /// <remarks>Original behavior: rejected or partially failed attempts retain additions to daily budgets.</remarks>
    public void SetWeeklyBudget(Plan plan)
    {
        bool notDecided = true;
        while (notDecided)
        {
            try
            {
                Console.WriteLine("How much money are you planning to spend? Enter a integer number.");
                foreach (Day day in days)
                {
                    Console.WriteLine(day.GetName() + ": ");
                    day.AddBudget(Options.ReadInteger());
                }
                Console.WriteLine("You will spend $" + GetTotalBudget().StringFormat() + " in this week.");
                notDecided = !ConfirmBudget(plan);
            }
            catch (Exception e) when (e is not EndOfStreamException)
            {
                Console.WriteLine("Error. Let's plan the budget again.");
            }
        }
    }

    /// <summary>Prompts for one integer budget, sets it on every day, and saves the week when confirmed.</summary>
    public void SetWeeklyBudgetSame(Plan plan)
    {
        bool notDecided = true;
        while (notDecided)
        {
            try
            {
                Console.WriteLine("How much money are you planning to spend every day this week? Enter a integer number.");
                int amount = Options.ReadInteger();
                foreach (Day day in days)
                    day.SetBudget(amount);
                DisplayDays();
                Console.WriteLine("You will spend $" + GetTotalBudget().StringFormat() + " in this week.");
                notDecided = !ConfirmBudget(plan);
            }
            catch (Exception e) when (e is not EndOfStreamException)
            {
                Console.WriteLine("Error. Let's plan the budget again.");
            }
        }
    }

    /// <summary>Reads y/n confirmation, marks and appends this week on y, or requests replanning on n.</summary>
    private bool ConfirmBudget(Plan plan)
    {
        Console.WriteLine("Are you good with this budget?(y/n)");
        while (true)
        {
            string response = Options.ReadInput().Trim();
            if (string.Equals(response, "y", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Perfect!");
                plan.AddWeek(this);
                planComplete = true;
                return true;
            }
            if (string.Equals(response, "n", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Ok! Let's plan the budget again.");
                return false;
            }
            Console.WriteLine("Invalid input. Are you good with this budget?(y/n)");
        }
    }

    /// <summary>Prints numbered days with spending/planned amounts.</summary>
    public void DisplayDays()
    {
        string format = "";
        foreach (Day day in days)
            format += "    " + (days.IndexOf(day) + 1) + ". " + day.GetName() + ": "
                + day.GetSpent().StringFormat() + "/"
                + day.GetPlannedBudget().StringFormat() + " " + day.GetPlannedMeal().GetName() + "\n";
        Console.WriteLine(format);
    }

    /// <summary>Serializes name, spending total, planned total, and seven spent/planned fields.</summary>
    /// <remarks>Names are not CSV-escaped, and the original spending-total bug is retained.</remarks>
    public string FileFormat()
    {
        string format = name + "," + GetSepntTotal().StringFormat() + "," + GetTotalBudget().StringFormat();
        for (int i = 0; i < 7; i++)
            format += "," + GetDailySpent(i).StringFormat() + "/" + GetDailyBudget(i).StringFormat();
        return format;
    }
}
