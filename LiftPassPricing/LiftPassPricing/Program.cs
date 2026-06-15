using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;

namespace LiftPassPricing;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddControllers();

        var app = builder.Build();
        app.MapControllers();
        app.Run();
    }
}


[ApiController]
[Route("{controller}")]
public class LiftPassPricingController : ControllerBase
{
    public readonly MySqlConnection connection;

    public LiftPassPricingController()
    {
        this.connection = new MySqlConnection
        {
            ConnectionString = @"Database=lift_pass;Data Source=localhost;User Id=root;Password=mysql"
        };
        connection.Open();
    }
    
    [HttpGet("/prices")]
    public string prices()
    {
        int? age = this.Request.Query["age"].ToString().Length > 0 ? Int32.Parse(this.Request.Query["age"]) : null;

        using (var costCmd = new MySqlCommand( 
                   $"""
                    SELECT cost FROM base_price WHERE type = '{this.Request.Query["type"]}'
                    """
                   , connection))
        {
            costCmd.Prepare();
            double result = (int)costCmd.ExecuteScalar();

            int reduction;
            var isHoliday = false;

            if (age != null && age < 6)
            {
                return "{ \"cost\": 0}";
            }
            else
            {
                reduction = 0;

                if (!"night".Equals(this.Request.Query["type"]))
                {
                    using (var holidayCmd = new MySqlCommand( //
                               "SELECT * FROM holidays", connection))
                    {
                        holidayCmd.Prepare();
                        using (var holidays = holidayCmd.ExecuteReader())
                        {
                            while (holidays.Read())
                            {
                                var holiday = holidays.GetDateTime("holiday");
                                if (this.Request.Query["date"].ToString().Length > 0)
                                {
                                    DateTime d = DateTime.ParseExact(this.Request.Query["date"], "yyyy-MM-dd",
                                        CultureInfo.InvariantCulture);
                                    if (d.Year == holiday.Year &&
                                        d.Month == holiday.Month &&
                                        d.Date == holiday.Date)
                                    {
                                        isHoliday = true;
                                    }
                                }
                            }
                        }
                    }

                    if (this.Request.Query["date"].ToString().Length > 0)
                    {
                        DateTime d = DateTime.ParseExact(this.Request.Query["date"], "yyyy-MM-dd",
                            CultureInfo.InvariantCulture);
                        if (!isHoliday && (int)d.DayOfWeek == 1)
                        {
                            reduction = 35;
                        }
                    }

                    // TODO apply reduction for others
                    if (age != null && age < 15)
                    {
                        return "{ \"cost\": " + (int)Math.Ceiling(result * .7) + "}";
                    }
                    else
                    {
                        if (age == null)
                        {
                            double cost = result * (1 - reduction / 100.0);
                            return "{ \"cost\": " + (int)Math.Ceiling(cost) + "}";
                        }
                        else
                        {
                            if (age > 64)
                            {
                                double cost = result * .75 * (1 - reduction / 100.0);
                                return "{ \"cost\": " + (int)Math.Ceiling(cost) + "}";
                            }
                            else
                            {
                                double cost = result * (1 - reduction / 100.0);
                                return "{ \"cost\": " + (int)Math.Ceiling(cost) + "}";
                            }
                        }
                    }
                }
                else
                {
                    if (age != null && age >= 6)
                    {
                        if (age > 64)
                        {
                            return "{ \"cost\": " + (int)Math.Ceiling(result * .4) + "}";
                        }
                        else
                        {
                            return "{ \"cost\": " + result + "}";
                        }
                    }
                    else
                    {
                        return "{ \"cost\": 0}";
                    }
                }
            }
        }
    }
}