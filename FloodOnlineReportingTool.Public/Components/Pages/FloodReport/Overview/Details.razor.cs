using FloodOnlineReportingTool.Database.Repositories;
using FloodOnlineReportingTool.Public.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace FloodOnlineReportingTool.Public.Components.Pages.FloodReport.Overview
{
    public partial class Details(
        IFloodReportSourceRepository floodReportSourceRepository
    )
    {
        [Parameter]
        public string? FloodReportSourceReference { get; set; }

        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

        private readonly CancellationTokenSource _cts = new();

        private bool _authReady;
        private bool _userOwnsReport;
        private bool _needsMfa;

        protected override async Task OnInitializedAsync()
        {
            _userOwnsReport = false;
        }

        protected override async Task OnParametersSetAsync()
        {
            _authReady = false;
            _userOwnsReport = false;
            _needsMfa = false;

            var state = await AuthenticationState;
            var user = state.User;

            if (user.IsAuthenticated)
            {
                if (!string.IsNullOrWhiteSpace(FloodReportSourceReference)
                    && !string.IsNullOrWhiteSpace(user.UserId))
                {
                    _userOwnsReport = await floodReportSourceRepository.ReportOwnedByUser(
                        user.UserId, FloodReportSourceReference, _cts.Token);
                }

                _needsMfa = !_userOwnsReport && !MfaAccess.HasMfa(user);
            }

            _authReady = true;
        }
    }
}
