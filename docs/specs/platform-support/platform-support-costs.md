# Platform Support - Cost Considerations

## Related Spec

[Platform Support](./platform-support.md)

## Resources Required

- **No new infrastructure, services, or licenses.** The point of the license holds is to avoid paying for one: staying on MassTransit 8.5.12 and MediatR 12.5.x avoids the Massient subscription and the Lucky Penny commercial license.
- **CI compute:** the test matrix goes from one framework (net10.0) to two (net10.0 and net11.0), so unit and integration jobs roughly double in minutes. GitHub Actions minutes for this repository are the only recurring cost affected.
- **Personnel:** staged work across six pieces. Effort is not estimated here; it is sized in Jira per feature spec.

## Budget Status

Unknown. This is maintenance work on an open-source library. No budget approval is recorded.

## 3-Year Cost Projections

- **CI minutes:** a fixed increase from the second framework. It grows with the test suite, not with customers or traffic. When the next framework is added and the oldest dropped, the matrix stays at two frameworks, so cost is steady.
- **Recurring effort:** one framework addition and one removal per year (.NET ships annually, with a two-year support window for STS and three years for LTS). This work is the template for that annual cycle.
- **Held packages:** the hold on MassTransit 8.x and MediatR 12.x is a deferred cost. If those lines stop receiving fixes, RCommon must either pay for the commercial versions, replace the dependency, or stop supporting that integration. This is a decision to revisit at each release, not a current spend.
