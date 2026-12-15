import { useEffect, useMemo, useState } from 'react';
import Button from '../../../components/common/Button';
import FormField from '../../../components/common/FormField';
import { NavIcon } from '../../../components/common/NavIcons';
import { getLocalTodayDate } from '../utils/instructorUi';

export const DAYS = [
  { value: 1, label: 'Monday', short: 'Mon' },
  { value: 2, label: 'Tuesday', short: 'Tue' },
  { value: 3, label: 'Wednesday', short: 'Wed' },
  { value: 4, label: 'Thursday', short: 'Thu' },
  { value: 5, label: 'Friday', short: 'Fri' },
  { value: 6, label: 'Saturday', short: 'Sat' },
  { value: 7, label: 'Sunday', short: 'Sun' },
];

const DURATION_PRESETS = [
  { label: '50m', minutes: 50 },
  { label: '1h', minutes: 60 },
  { label: '1h 30m', minutes: 90 },
  { label: '2h', minutes: 120 },
];

const CLOCK_HOURS = [12, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];
const CLOCK_MINUTES = [0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55];

export function parseIsoDate(dateStr) {
  if (!dateStr) return null;
  const parts = dateStr.split('-').map(Number);
  if (parts.length !== 3 || parts.some(Number.isNaN)) return null;
  return new Date(parts[0], parts[1] - 1, parts[2]);
}

export function formatIsoDate(date) {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

export function getIsoWeekdayFromDate(dateStr) {
  const date = parseIsoDate(dateStr);
  if (!date) return null;
  const jsDay = date.getDay();
  return jsDay === 0 ? 7 : jsDay;
}

export function getNextDateForWeekday(baseDateStr, isoWeekday) {
  const base = parseIsoDate(baseDateStr) || new Date();
  const currentIso = base.getDay() === 0 ? 7 : base.getDay();
  const offset = (isoWeekday - currentIso + 7) % 7;
  const target = new Date(base.getFullYear(), base.getMonth(), base.getDate() + offset);
  return formatIsoDate(target);
}

export function parseTimeToMinutes(timeStr) {
  if (!timeStr) return null;
  const [hh, mm] = timeStr.split(':').map(Number);
  if (Number.isNaN(hh) || Number.isNaN(mm)) return null;
  return hh * 60 + mm;
}

export function formatMinutesToTime(totalMinutes) {
  const clamped = Math.min(23 * 60 + 59, Math.max(0, totalMinutes));
  const hh = String(Math.floor(clamped / 60)).padStart(2, '0');
  const mm = String(clamped % 60).padStart(2, '0');
  return `${hh}:${mm}`;
}

function formatTime12h(timeStr) {
  const total = parseTimeToMinutes(timeStr);
  if (total === null) return 'Select time';
  const hh24 = Math.floor(total / 60);
  const mm = String(total % 60).padStart(2, '0');
  const period = hh24 >= 12 ? 'PM' : 'AM';
  const hh12 = hh24 % 12 === 0 ? 12 : hh24 % 12;
  return `${String(hh12).padStart(2, '0')}:${mm} ${period}`;
}

function buildMonthGrid(monthDate) {
  const year = monthDate.getFullYear();
  const month = monthDate.getMonth();
  const firstOfMonth = new Date(year, month, 1);
  const firstIsoDay = firstOfMonth.getDay() === 0 ? 7 : firstOfMonth.getDay();
  const gridStart = new Date(year, month, 1 - (firstIsoDay - 1));
  const cells = [];
  for (let i = 0; i < 42; i += 1) {
    const d = new Date(gridStart.getFullYear(), gridStart.getMonth(), gridStart.getDate() + i);
    const isoWeekday = d.getDay() === 0 ? 7 : d.getDay();
    cells.push({
      dateStr: formatIsoDate(d),
      dayNumber: d.getDate(),
      inCurrentMonth: d.getMonth() === month,
      isoWeekday,
    });
  }
  return cells;
}

export function DropdownSelectField({
  id,
  label,
  placeholder,
  value,
  options,
  disabled = false,
  error = '',
  alignRight = false,
  isOpen,
  onToggle,
  onSelect,
  onClose,
}) {
  const selected = options.find((opt) => String(opt.value) === String(value));

  return (
    <div className="picker-field">
      <FormField label={label} htmlFor={id} error={error} required>
        <button
          id={id}
          type="button"
          className={`picker-trigger ${isOpen ? 'open' : ''}`}
          disabled={disabled}
          aria-expanded={isOpen}
          aria-haspopup="listbox"
          onClick={onToggle}
        >
          <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
            {selected ? selected.label : placeholder}
          </span>
          <svg
            width="15"
            height="15"
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            strokeWidth="2"
            strokeLinecap="round"
            strokeLinejoin="round"
            aria-hidden="true"
            style={{ flexShrink: 0 }}
          >
            <polyline points="6 9 12 15 18 9" />
          </svg>
        </button>
      </FormField>

      {isOpen && !disabled && (
        <div
          className={`picker-popover dropdown-popover ${alignRight ? 'align-right' : ''}`}
          role="listbox"
          aria-label={label}
        >
          {options.length === 0 ? (
            <div style={{ padding: '0.5rem 0.65rem', fontSize: '0.82rem', color: 'var(--text-secondary)' }}>
              No options available.
            </div>
          ) : (
            options.map((opt) => {
              const active = String(opt.value) === String(value);
              return (
                <button
                  key={opt.value}
                  type="button"
                  role="option"
                  aria-selected={active}
                  className={`dropdown-option ${active ? 'active' : ''}`}
                  onClick={() => {
                    onSelect(String(opt.value));
                    onClose();
                  }}
                >
                  <span style={{ fontWeight: 600, fontSize: '0.85rem' }}>{opt.label}</span>
                  {opt.subLabel && <span className="dropdown-option-sub">{opt.subLabel}</span>}
                </button>
              );
            })
          )}
        </div>
      )}
    </div>
  );
}

export function DayCalendarField({
  id,
  dayOfWeek,
  effectiveFrom,
  activeDaysSet,
  error = '',
  isOpen,
  onToggle,
  onSelectDate,
  onSelectWeekday,
  onClose,
}) {
  const [viewMonth, setViewMonth] = useState(() => {
    const parsed = parseIsoDate(effectiveFrom) || new Date();
    return new Date(parsed.getFullYear(), parsed.getMonth(), 1);
  });

  useEffect(() => {
    if (!isOpen) return;
    const parsed = parseIsoDate(effectiveFrom) || new Date();
    setViewMonth(new Date(parsed.getFullYear(), parsed.getMonth(), 1));
  }, [isOpen, effectiveFrom]);

  const monthCells = useMemo(() => buildMonthGrid(viewMonth), [viewMonth]);
  const monthLabel = viewMonth.toLocaleDateString('en-US', { month: 'long', year: 'numeric' });
  const todayStr = getLocalTodayDate();
  const dayLabel = DAYS.find((d) => String(d.value) === String(dayOfWeek))?.label || 'Select day';

  return (
    <div className="picker-field">
      <FormField label="Day of Week" htmlFor={id} error={error} required>
        <button
          id={id}
          type="button"
          className={`picker-trigger ${isOpen ? 'open' : ''}`}
          aria-expanded={isOpen}
          aria-haspopup="dialog"
          onClick={onToggle}
        >
          <span>{dayLabel}</span>
          <NavIcon name="calendar" size={16} />
        </button>
      </FormField>

      {isOpen && (
        <div className="picker-popover" role="dialog" aria-label="Choose schedule day from calendar">
          <div className="mini-calendar-header">
            <button
              type="button"
              className="mini-calendar-nav"
              aria-label="Previous month"
              onClick={() =>
                setViewMonth((prev) => new Date(prev.getFullYear(), prev.getMonth() - 1, 1))
              }
            >
              ‹
            </button>
            <strong style={{ fontSize: '0.88rem' }}>{monthLabel}</strong>
            <button
              type="button"
              className="mini-calendar-nav"
              aria-label="Next month"
              onClick={() =>
                setViewMonth((prev) => new Date(prev.getFullYear(), prev.getMonth() + 1, 1))
              }
            >
              ›
            </button>
          </div>

          <div className="mini-calendar-grid">
            {DAYS.map((d) => (
              <div
                key={d.value}
                className={`mini-calendar-weekday ${String(dayOfWeek) === String(d.value) ? 'active-day' : ''}`}
              >
                {d.short.slice(0, 2)}
              </div>
            ))}

            {monthCells.map((cell) => {
              const isSelected = cell.dateStr === effectiveFrom;
              const isMatchingDay = String(cell.isoWeekday) === String(dayOfWeek);
              const hasScheduleDot = activeDaysSet?.has(cell.isoWeekday);
              const isToday = cell.dateStr === todayStr;

              const classes = [
                'mini-calendar-day',
                !cell.inCurrentMonth ? 'outside' : '',
                isMatchingDay && cell.inCurrentMonth ? 'matching-weekday' : '',
                isToday ? 'today-ring' : '',
                isSelected ? 'selected-date' : '',
              ]
                .filter(Boolean)
                .join(' ');

              return (
                <button
                  key={cell.dateStr}
                  type="button"
                  className={classes}
                  onClick={() => {
                    onSelectDate(cell.dateStr, cell.isoWeekday);
                    onClose();
                  }}
                >
                  <span>{cell.dayNumber}</span>
                  {hasScheduleDot && <span className="mini-calendar-dot" aria-hidden="true" />}
                </button>
              );
            })}
          </div>

          <div className="chip-group" style={{ marginTop: '0.6rem', paddingTop: '0.5rem', borderTop: '1px solid var(--border-color)' }}>
            {DAYS.map((d) => (
              <button
                key={d.value}
                type="button"
                className={`chip-btn ${String(dayOfWeek) === String(d.value) ? 'active' : ''}`}
                onClick={() => {
                  onSelectWeekday(String(d.value));
                  onClose();
                }}
              >
                {d.short}
              </button>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

export function ClockTimeField({
  id,
  label,
  value,
  error = '',
  alignRight = false,
  isOpen,
  onToggle,
  onChange,
  onClose,
  referenceStartTime = null,
}) {
  const [mode, setMode] = useState('hour');

  useEffect(() => {
    if (isOpen) setMode('hour');
  }, [isOpen]);

  const totalMins = parseTimeToMinutes(value) ?? 8 * 60 + 30;
  const hh24 = Math.floor(totalMins / 60);
  const mm = totalMins % 60;
  const isPm = hh24 >= 12;
  const hour12 = hh24 % 12 === 0 ? 12 : hh24 % 12;

  function updateHour12(nextHour12, nextPm = isPm) {
    const next24 = nextPm
      ? (nextHour12 === 12 ? 12 : nextHour12 + 12)
      : (nextHour12 === 12 ? 0 : nextHour12);
    onChange(formatMinutesToTime(next24 * 60 + mm));
  }

  function updateMinute(nextMin) {
    onChange(formatMinutesToTime(hh24 * 60 + nextMin));
  }

  const dialAngleDeg = mode === 'hour' ? (hour12 % 12) * 30 - 90 : mm * 6 - 90;
  const dialAngleRad = (dialAngleDeg * Math.PI) / 180;
  const handX = 88 + 66 * Math.cos(dialAngleRad);
  const handY = 88 + 66 * Math.sin(dialAngleRad);
  const refStartMins = referenceStartTime ? parseTimeToMinutes(referenceStartTime) : null;

  return (
    <div className="picker-field">
      <FormField label={label} htmlFor={id} error={error} required>
        <button
          id={id}
          type="button"
          className={`picker-trigger ${isOpen ? 'open' : ''}`}
          aria-expanded={isOpen}
          aria-haspopup="dialog"
          onClick={onToggle}
        >
          <span>{formatTime12h(value)}</span>
          <NavIcon name="clock" size={16} />
        </button>
      </FormField>

      {isOpen && (
        <div
          className={`picker-popover open-up ${alignRight ? 'align-right' : ''}`}
          role="dialog"
          aria-label={`Select ${label}`}
        >
          <div className="clock-header">
            <div className="clock-readout">
              <button
                type="button"
                className={`clock-part-btn ${mode === 'hour' ? 'active' : ''}`}
                onClick={() => setMode('hour')}
              >
                {String(hour12).padStart(2, '0')}
              </button>
              <span>:</span>
              <button
                type="button"
                className={`clock-part-btn ${mode === 'minute' ? 'active' : ''}`}
                onClick={() => setMode('minute')}
              >
                {String(mm).padStart(2, '0')}
              </button>
            </div>
            <div className="chip-group">
              <button
                type="button"
                className={`chip-btn ${!isPm ? 'active' : ''}`}
                onClick={() => updateHour12(hour12, false)}
              >
                AM
              </button>
              <button
                type="button"
                className={`chip-btn ${isPm ? 'active' : ''}`}
                onClick={() => updateHour12(hour12, true)}
              >
                PM
              </button>
            </div>
          </div>

          <div className="clock-dial">
            <svg className="clock-dial-svg" width="176" height="176" viewBox="0 0 176 176" aria-hidden="true">
              <line x1="88" y1="88" x2={handX} y2={handY} stroke="var(--nav-active)" strokeWidth="2" />
              <circle cx="88" cy="88" r="4" fill="var(--nav-active)" />
            </svg>

            {mode === 'hour'
              ? CLOCK_HOURS.map((hr, idx) => {
                  const rad = ((idx * 30 - 90) * Math.PI) / 180;
                  const x = 88 + 66 * Math.cos(rad);
                  const y = 88 + 66 * Math.sin(rad);
                  return (
                    <button
                      key={hr}
                      type="button"
                      className={`clock-dial-btn ${hour12 === hr ? 'active' : ''}`}
                      style={{ left: `${x}px`, top: `${y}px` }}
                      onClick={() => {
                        updateHour12(hr, isPm);
                        setMode('minute');
                      }}
                    >
                      {hr}
                    </button>
                  );
                })
              : CLOCK_MINUTES.map((minVal, idx) => {
                  const rad = ((idx * 30 - 90) * Math.PI) / 180;
                  const x = 88 + 66 * Math.cos(rad);
                  const y = 88 + 66 * Math.sin(rad);
                  return (
                    <button
                      key={minVal}
                      type="button"
                      className={`clock-dial-btn ${mm === minVal ? 'active' : ''}`}
                      style={{ left: `${x}px`, top: `${y}px` }}
                      onClick={() => {
                        updateMinute(minVal);
                        onClose();
                      }}
                    >
                      {String(minVal).padStart(2, '0')}
                    </button>
                  );
                })}
          </div>

          {refStartMins !== null && (
            <div className="chip-group" style={{ marginBottom: '0.55rem' }}>
              {DURATION_PRESETS.map((preset) => (
                <button
                  key={preset.minutes}
                  type="button"
                  className={`chip-btn ${totalMins - refStartMins === preset.minutes ? 'active' : ''}`}
                  onClick={() => {
                    onChange(formatMinutesToTime(refStartMins + preset.minutes));
                    onClose();
                  }}
                >
                  +{preset.label}
                </button>
              ))}
            </div>
          )}

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '0.5rem', paddingTop: '0.45rem', borderTop: '1px solid var(--border-color)' }}>
            <span style={{ fontSize: '0.76rem', color: 'var(--text-secondary)' }}>
              {mode === 'hour' ? 'Click hour, then minute' : 'Click minute to set'}
            </span>
            <Button type="button" style={{ padding: '0.32rem 0.7rem', fontSize: '0.8rem' }} onClick={onClose}>
              Done
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}
