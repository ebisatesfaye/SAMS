export default function FormField({
  id,
  label,
  type = 'text',
  value,
  onChange,
  placeholder = '',
  error = '',
  required = false,
  disabled = false,
  autoComplete,
}) {
  return (
    <div className="form-field">
      {label && (
        <label htmlFor={id}>
          {label} {required && <span aria-hidden="true">*</span>}
        </label>
      )}
      <input
        id={id}
        name={id}
        type={type}
        value={value}
        onChange={onChange}
        placeholder={placeholder}
        required={required}
        disabled={disabled}
        autoComplete={autoComplete}
      />
      {error && <span className="form-error">{error}</span>}
    </div>
  );
}

