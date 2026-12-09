// One colour per day. Light enough for dark text, and they show up on both
// the map and the dark-brown theme. After day 6 the colours repeat.
export const DAY_COLORS = ['#e07a5f', '#81b29a', '#f2cc8f', '#7fa7d9', '#c39bd3', '#f28482']

export const dayColor = (dayIndex) => DAY_COLORS[dayIndex % DAY_COLORS.length]