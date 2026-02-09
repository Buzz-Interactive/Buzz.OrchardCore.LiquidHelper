using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Buzz.OrchardCore.LiquidHelper.Models;
using Buzz.OrchardCore.LiquidHelper.Services;
using OrchardCore.ContentManagement;
using OrchardCore.ContentManagement.Records;
using YesSql;

namespace Buzz.OrchardCore.LiquidHelper.Sample.Web;

/// <summary>
/// Sample provider demonstrating how to query content items and add them to the Liquid Helper.
/// This shows the pattern that would be used in Buzz.OrchardCore.Forms.
/// </summary>
/// <remarks>
/// In a real Forms module, you would:
/// 1. Query all published Form content items
/// 2. For each form, enumerate its fields from BagPart
/// 3. Generate LiquidHelperItems for each field
/// </remarks>
public class SampleLiquidHelperProvider(ISession session) : ILiquidHelperItemProvider
{
    public string Category => "Forms";

    public string ParentCategory => "Content";

    public int Order => 100;

    public async Task<IReadOnlyList<LiquidHelperItem>> GetItemsAsync()
    {
        var items = new List<LiquidHelperItem>();

        // Query all published Form content items
        // In a real implementation, "Form" would be your actual content type name
        var forms = await session
            .Query<ContentItem, ContentItemIndex>()
            .Where(x => x.ContentType == "Form" && x.Published)
            .ListAsync();

        foreach (var form in forms)
        {
            var formName = form.DisplayText ?? form.ContentItemId;

            // In a real implementation, you would get the BagPart and enumerate its fields:
            //
            // var bagPart = form.As<BagPart>();
            // if (bagPart == null) continue;
            //
            // foreach (var fieldItem in bagPart.ContentItems)
            // {
            //     var formFieldPart = fieldItem.As<FormFieldPart>();
            //     var inputPart = fieldItem.As<FormFieldInputPart>();
            //
            //     if (formFieldPart?.Name == null) continue;
            //
            //     items.Add(new LiquidHelperItem
            //     {
            //         Name = formFieldPart.Name,
            //         DisplayName = formFieldPart.Name,
            //         Description = $"Form field from '{formName}'",
            //         Syntax = $"{{{{ Request.Form[\"{formFieldPart.Name}\"] }}}}",
            //         Category = "Forms",
            //         Subcategory = formName,
            //         Badge = inputPart?.Type ?? "Unknown",
            //         BadgeClass = GetBadgeClass(inputPart?.Type),
            //     });
            // }

            // For this sample, we'll simulate form fields based on the form's DisplayText
            items.AddRange(CreateSampleFieldsForForm(formName));
        }

        // If no forms exist in the database, add static sample data for demonstration
        if (items.Count == 0)
        {
            items.AddRange(CreateStaticSampleData());
        }

        return items.AsReadOnly();
    }

    private static IEnumerable<LiquidHelperItem> CreateSampleFieldsForForm(string formName)
    {
        // Simulated fields - in reality these would come from the BagPart
        yield return new LiquidHelperItem
        {
            Name = "Name",
            DisplayName = "Name",
            Description = $"Name field from '{formName}'",
            Syntax = "{{ Request.Form[\"Name\"] }}",
            Category = "Forms",
            Subcategory = formName,
            Badge = "Text",
            BadgeClass = "bg-info",
        };

        yield return new LiquidHelperItem
        {
            Name = "Email",
            DisplayName = "Email",
            Description = $"Email field from '{formName}'",
            Syntax = "{{ Request.Form[\"Email\"] }}",
            Category = "Forms",
            Subcategory = formName,
            Badge = "Email",
            BadgeClass = "bg-primary",
        };
    }

    private static IEnumerable<LiquidHelperItem> CreateStaticSampleData()
    {
        // Static sample data shown when no Form content items exist
        return new List<LiquidHelperItem>
        {
            // Contact Form fields
            new()
            {
                Name = "FirstName",
                DisplayName = "First Name",
                Description = "Customer's first name from the contact form",
                Syntax = "{{ Request.Form[\"FirstName\"] }}",
                Category = "Forms",
                Subcategory = "Contact Form",
                Badge = "Text",
                BadgeClass = "bg-info",
            },
            new()
            {
                Name = "LastName",
                DisplayName = "Last Name",
                Description = "Customer's last name from the contact form",
                Syntax = "{{ Request.Form[\"LastName\"] }}",
                Category = "Forms",
                Subcategory = "Contact Form",
                Badge = "Text",
                BadgeClass = "bg-info",
            },
            new()
            {
                Name = "Email",
                DisplayName = "Email Address",
                Description = "Customer's email address",
                Syntax = "{{ Request.Form[\"Email\"] }}",
                Category = "Forms",
                Subcategory = "Contact Form",
                Badge = "Email",
                BadgeClass = "bg-primary",
            },
            new()
            {
                Name = "Message",
                DisplayName = "Message",
                Description = "Message content from the contact form",
                Syntax = "{{ Request.Form[\"Message\"] }}",
                Category = "Forms",
                Subcategory = "Contact Form",
                Badge = "TextArea",
                BadgeClass = "bg-secondary",
            },

            // Newsletter form fields
            new()
            {
                Name = "NewsletterEmail",
                DisplayName = "Email",
                Description = "Email address for newsletter subscription",
                Syntax = "{{ Request.Form[\"NewsletterEmail\"] }}",
                Category = "Forms",
                Subcategory = "Newsletter Signup",
                Badge = "Email",
                BadgeClass = "bg-primary",
            },
            new()
            {
                Name = "Frequency",
                DisplayName = "Frequency",
                Description = "How often to receive the newsletter",
                Syntax = "{{ Request.Form[\"Frequency\"] }}",
                Category = "Forms",
                Subcategory = "Newsletter Signup",
                Badge = "Select",
                BadgeClass = "bg-warning text-dark",
            },
        };
    }

    // Helper to map field types to badge classes
    // private static string GetBadgeClass(string? fieldType) => fieldType switch
    // {
    //     "text" => "bg-info",
    //     "email" => "bg-primary",
    //     "textarea" => "bg-secondary",
    //     "select" => "bg-warning text-dark",
    //     "checkbox" => "bg-success",
    //     "radio" => "bg-success",
    //     _ => "bg-light text-dark",
    // };
}
