using System;
using System.Collections.Generic;
using System.Linq;
namespace Tactiqon.Domain.Clubs
{
    public sealed class ClubStaffDepartment
    {
        private readonly List<ClubStaffMember> _members = new List<ClubStaffMember>();
        public IReadOnlyList<ClubStaffMember> Members => _members.AsReadOnly();
        public long WeeklyWages => _members.Sum(member => member.WeeklyWage);
        public double AverageQuality => _members.Count == 0 ? 0 : _members.Average(member => member.Quality);
        public int Count(StaffRole role) => _members.Count(member => member.Role == role);
        public void Hire(ClubStaffMember member, ClubFinances finances)
        {
            if (member == null || finances == null) throw new ArgumentNullException(member == null ? nameof(member) : nameof(finances));
            if (_members.Any(item => item.Id == member.Id)) throw new InvalidOperationException("Staff member is already employed.");
            if (!finances.CanAffordWeeklyWage(member.WeeklyWage)) throw new InvalidOperationException("Weekly wage budget exceeded.");
            _members.Add(member); finances.SetStaffWages(WeeklyWages);
        }
        public void Fire(string staffId, ClubFinances finances)
        {
            ClubStaffMember member = _members.FirstOrDefault(item => item.Id == staffId);
            if (member == null) throw new KeyNotFoundException("Staff member not found.");
            _members.Remove(member); finances.SetStaffWages(WeeklyWages);
        }
        public ClubStaffMember Best(StaffRole role) => _members.Where(member => member.Role == role)
            .OrderByDescending(member => member.Quality).FirstOrDefault();

        /// <summary>Advances every employed staff member by one season and returns the number who improved.</summary>
        public int AdvanceSeason()
        {
            int improved = 0;
            for (int i = 0; i < _members.Count; i++)
            {
                ClubStaffMember current = _members[i];
                ClubStaffMember advanced = current.AdvanceSeason();
                if (advanced.Quality > current.Quality) improved++;
                _members[i] = advanced;
            }
            return improved;
        }

        internal void RestoreMembers(IEnumerable<ClubStaffMember> members, ClubFinances finances)
        {
            if (members == null || finances == null)
                throw new ArgumentNullException(members == null ? nameof(members) : nameof(finances));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ClubStaffMember member in members)
            {
                if (member == null || !ids.Add(member.Id))
                    throw new InvalidOperationException("Saved staff list contains a null or duplicate member.");
                _members.Add(member);
            }
            finances.SetStaffWages(WeeklyWages);
        }
    }
}