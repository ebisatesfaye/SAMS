export default function FormField({
  id,
  htmlFor,
  label,
  type = 'text',
  value,
  onChange,
  placeholder = '',
  error = '',
  required = false,
  disabled = false,
  autoComplete,
  children,
}) {
  const targetId = htmlFor || id;

  return (
    <div className="form-field">
      {label && (
        <label htmlFor={targetId}>
          {label} {required && <span aria-hidden="true">*</span>}
        </label>
      )}
      {children || (
        <input
          id={targetId}
          name={targetId}
          type={type}
          value={value}
          onChange={onChange}
          placeholder={placeholder}
          required={required}
          disabled={disabled}
          autoComplete={autoComplete}
        />
      )}
      {error && <span className="form-error">{error}</span>}
    </div>
  );
}
