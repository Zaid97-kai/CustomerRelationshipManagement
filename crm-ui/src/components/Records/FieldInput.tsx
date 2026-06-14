import type { ApiField } from '../../types/api';
import ReferenceSelect from './ReferenceSelect';

interface Props {
  field: ApiField;
  value: unknown;
  onChange: (value: unknown) => void;
  readOnly?: boolean;
}

export default function FieldInput({ field, value, onChange, readOnly = false }: Props) {
  const label = field.displayName || field.name;
  const required = !field.isNullable;
  const strValue = value === null || value === undefined ? '' : String(value);

  const inputBase =
    'w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 ' +
    'focus:outline-none focus:ring-2 focus:ring-brand-500/30 focus:border-brand-400 ' +
    'disabled:bg-slate-50 disabled:text-slate-400 disabled:cursor-not-allowed ' +
    'placeholder:text-slate-300';

  function renderInput() {
    switch (field.type) {
      case 'Bool':
        return (
          <div className="flex items-center gap-3 pt-1">
            <button
              type="button"
              disabled={readOnly}
              onClick={() => onChange(!value)}
              className={`relative w-10 h-5 rounded-full transition-colors ${value ? 'bg-brand-600' : 'bg-slate-200'} disabled:opacity-50`}
            >
              <span className={`absolute top-0.5 left-0.5 w-4 h-4 bg-white rounded-full shadow transition-transform ${value ? 'translate-x-5' : ''}`} />
            </button>
            <span className="text-sm text-slate-600">{value ? 'Yes' : 'No'}</span>
          </div>
        );

      case 'Int':
      case 'Long':
      case 'Decimal':
      case 'Money':
        return (
          <input
            type="number"
            step={field.type === 'Int' || field.type === 'Long' ? '1' : '0.01'}
            className={inputBase}
            value={strValue}
            onChange={e => onChange(e.target.value === '' ? '' : Number(e.target.value))}
            required={required}
            disabled={readOnly}
            placeholder={`Enter ${label.toLowerCase()}…`}
          />
        );

      case 'DateTime':
      case 'Date':
        return (
          <input
            type={field.type === 'Date' ? 'date' : 'datetime-local'}
            className={inputBase}
            value={strValue.slice(0, field.type === 'Date' ? 10 : 16)}
            onChange={e => onChange(e.target.value)}
            required={required}
            disabled={readOnly}
          />
        );

      case 'Time':
        return (
          <input
            type="time"
            className={inputBase}
            value={strValue}
            onChange={e => onChange(e.target.value)}
            required={required}
            disabled={readOnly}
          />
        );

      case 'Email':
        return (
          <input
            type="email"
            className={inputBase}
            value={strValue}
            onChange={e => onChange(e.target.value)}
            required={required}
            disabled={readOnly}
            placeholder="user@example.com"
          />
        );

      case 'Url':
        return (
          <input
            type="url"
            className={inputBase}
            value={strValue}
            onChange={e => onChange(e.target.value)}
            required={required}
            disabled={readOnly}
            placeholder="https://…"
          />
        );

      case 'Phone':
        return (
          <input
            type="tel"
            className={inputBase}
            value={strValue}
            onChange={e => onChange(e.target.value)}
            required={required}
            disabled={readOnly}
            placeholder="+7 (999) 000-00-00"
          />
        );

      case 'Color':
        return (
          <div className="flex items-center gap-2">
            <input
              type="color"
              className="w-9 h-9 rounded border border-slate-200 cursor-pointer p-0.5"
              value={strValue || '#6366f1'}
              onChange={e => onChange(e.target.value)}
              disabled={readOnly}
            />
            <input
              type="text"
              className={inputBase}
              value={strValue}
              onChange={e => onChange(e.target.value)}
              placeholder="#6366f1"
              disabled={readOnly}
              maxLength={7}
            />
          </div>
        );

      case 'Json':
        return (
          <textarea
            className={`${inputBase} font-mono text-xs resize-y`}
            rows={4}
            value={strValue}
            onChange={e => onChange(e.target.value)}
            required={required}
            disabled={readOnly}
            placeholder="{}"
          />
        );

      case 'Reference':
        return (
          <ReferenceSelect
            referenceEntityName={field.referenceEntityName ?? ''}
            value={value}
            onChange={onChange}
            required={required}
            disabled={readOnly}
          />
        );

      case 'Binary':
        return (
          <div className="text-xs text-slate-400 italic py-2">Binary fields cannot be edited in the UI.</div>
        );

      default:
        // String, Guid, Enum, and fallback
        if (field.type === 'Enum') {
          // TODO: fetch allowed values from field metadata once stored
          return (
            <input
              type="text"
              className={inputBase}
              value={strValue}
              onChange={e => onChange(e.target.value)}
              required={required}
              disabled={readOnly}
              placeholder={`Enter ${label.toLowerCase()}…`}
            />
          );
        }
        return (
          <input
            type="text"
            className={inputBase}
            value={strValue}
            onChange={e => onChange(e.target.value)}
            required={required}
            disabled={readOnly}
            maxLength={field.maxLength ?? undefined}
            placeholder={`Enter ${label.toLowerCase()}…`}
          />
        );
    }
  }

  return (
    <div>
      <label className="block text-sm font-medium text-slate-700 mb-1.5">
        {label}
        {required && <span className="text-red-500 ml-0.5">*</span>}
        <span className="ml-2 text-xs font-normal text-slate-400">{field.typeName}</span>
      </label>
      {renderInput()}
      {field.maxLength && field.type === 'String' && (
        <p className="mt-1 text-xs text-slate-400">Max {field.maxLength} characters</p>
      )}
    </div>
  );
}
