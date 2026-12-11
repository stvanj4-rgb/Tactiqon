using System;
using System.Collections.Generic;
using System.Linq;
namespace Tactiqon.Simulation.Matches
{
    public static class MatchTimelineBuilder
    {
        public static IReadOnlyList<MatchTimelineEntry> Build(IEnumerable<MatchEvent> events,
            int throughMinute=90, bool majorEventsOnly=false)
        {
            if(events==null)throw new ArgumentNullException(nameof(events));
            return events.Where(e=>e.Minute<=throughMinute)
                .Select(e=>new MatchTimelineEntry(e))
                .Where(e=>!majorEventsOnly||e.IsMajor)
                .OrderBy(e=>e.Minute).ToList().AsReadOnly();
        }
    }
}