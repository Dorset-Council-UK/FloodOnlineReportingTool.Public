using Microsoft.Playwright;

namespace FloodOnlineReportingTool.Public.Tests.BrowserTests.PageObjects;

public sealed class PrivacyPage
{
    private readonly IPage _page;
    private readonly ILocator _whatIsCollectedHeading;
    private readonly ILocator _whoIsProcessingHeading;
    private readonly ILocator _whoSharedWithHeading;
    private readonly ILocator _lawfulBasisHeading;
    private readonly ILocator _protectionHeading;
    private readonly ILocator _allFloodReportsInvestigatedHeadng;
    private readonly ILocator _accessDeletionUpdatingHeading;
    private readonly ILocator _icoGuidanceLink;
    private readonly ILocator _floodAndWaterManagementActLink;
    private readonly ILocator _icoMakeComplaintLink;

    public PrivacyPage(IPage page)
    {
        _page = page;
        _whatIsCollectedHeading = page.GetByRole(AriaRole.Heading, new()
        {
            Level = 2,
            Name = "What data is collected and what is it used for?",
            Exact = true,
        });
        _whoIsProcessingHeading = page.GetByRole(AriaRole.Heading, new()
        {
            Level = 2,
            Name = "Who is processing personal data?",
            Exact = true,
        });
        _whoSharedWithHeading = page.GetByRole(AriaRole.Heading, new()
        {
            Level = 2,
            Name = "Who will the data be shared with?",
            Exact = true,
        });
        _lawfulBasisHeading = page.GetByRole(AriaRole.Heading, new()
        {
            Level = 2,
            Name = "Lawful basis for processing data",
            Exact = true,
        });
        _protectionHeading = page.GetByRole(AriaRole.Heading, new()
        {
            Level = 2,
            Name = "Protecting your personal data",
            Exact = true,
        });
        _allFloodReportsInvestigatedHeadng = page.GetByRole(AriaRole.Heading, new()
        {
            Level = 2,
            Name = "Will all flood reports be investigated?",
            Exact = true,
        });
        _accessDeletionUpdatingHeading = page.GetByRole(AriaRole.Heading, new()
        {
            Level = 2,
            Name = "Access, deletion and updating of records",
            Exact = true,
        });
        _icoGuidanceLink = page.GetByRole(AriaRole.Link, new()
        {
            Name = "ico guidance",
        });
        _floodAndWaterManagementActLink = page.GetByRole(AriaRole.Link, new()
        {
            Name = "flood and water management act",
        });
        _icoMakeComplaintLink = page.GetByRole(AriaRole.Link, new()
        {
            Name = "information commissioner’s office (ICO)",
        });
    }

    public async Task<PrivacyPage> Goto()
    {
        await _page.GotoAsync("/");
        await _page.GetByRole(AriaRole.Heading, new()
        {
            Level = 1,
            Name = "Privacy",
            Exact = true,
        }).WaitForAsync();

        return this;
    }

    public ILocator WhatIsCollectedHeading => _whatIsCollectedHeading;
    public ILocator WhoIsProcessingHeading => _whoIsProcessingHeading;
    public ILocator WhoSharedWithHeading => _whoSharedWithHeading;
    public ILocator LawfulBasisHeading => _lawfulBasisHeading;
    public ILocator ProtectionHeading => _protectionHeading;
    public ILocator AllFloodReportsInvestigatedHeading => _allFloodReportsInvestigatedHeadng;
    public ILocator AccessDeletionUpdatingHeading => _accessDeletionUpdatingHeading;
    public ILocator IcoGuidanceLink => _icoGuidanceLink;
    public ILocator FloodAndWaterManagementActLink => _floodAndWaterManagementActLink;
    public ILocator IcoMakeComplaintLink => _icoMakeComplaintLink;
}