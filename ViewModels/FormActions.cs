namespace ELabel.ViewModels
{
    /// <summary>The buttons at the foot of an admin form, which stay in view while the form scrolls.</summary>
    public sealed record FormActions(string Submit, string BackUrl, string BackText = "Back to list", string SubmitStyle = "btn-primary", string SubmitIcon = "bi-check-lg");
}
