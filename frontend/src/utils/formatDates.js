// "2026-12-05", "2026-12-07" → "5–7 Dec 2026"
// 'T00:00' makes it local time; a bare date string is read as UTC and can shift a day.
const dateFormat = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', year: 'numeric' })

export function formatDates(start, end) {
  return dateFormat.formatRange(new Date(`${start}T00:00`), new Date(`${end}T00:00`))
}
