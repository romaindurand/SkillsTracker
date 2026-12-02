using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SkillsTracker
{
    internal sealed class Tracking
    {
        private const double DisplaySeconds = 5d;
        private readonly HashSet<int> pins = new HashSet<int>();
        private readonly Dictionary<int, double> deadlines = new Dictionary<int, double>();

        internal bool IsPinned(int skill) => pins.Contains(skill);

        internal void SetPinned(int skill, bool pinned)
        {
            if (pinned)
            {
                pins.Add(skill);
                deadlines.Remove(skill);
            }
            else
            {
                pins.Remove(skill);
            }
        }

        internal void RecordGain(int skill, double now)
        {
            if (!IsPinned(skill))
                deadlines[skill] = now + DisplaySeconds;
        }

        internal bool IsVisible(int skill, double now)
        {
            if (IsPinned(skill))
                return true;

            if (!deadlines.TryGetValue(skill, out double deadline))
                return false;

            if (now < deadline)
                return true;

            deadlines.Remove(skill);
            return false;
        }

        internal void ClearTemporary() => deadlines.Clear();

        internal void LoadPins(string saved)
        {
            pins.Clear();
            ClearTemporary();

            if (string.IsNullOrEmpty(saved))
                return;

            foreach (string value in saved.Split(','))
            {
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int skill))
                    pins.Add(skill);
            }
        }

        internal string SavePins() =>
            string.Join(",", pins.OrderBy(skill => skill).Select(skill => skill.ToString(CultureInfo.InvariantCulture)));
    }
}
