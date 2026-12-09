/**
 * Legacy InsidEdge input masks: the .NET MaskedTextBox masks of country.zip_mask and country.phone_mask.
 * "0" is a required digit, "9" an optional digit, "#" an optional digit or sign, "L" a required and "?" an optional
 * letter, "A" a required and "a" an optional letter or digit, "&" a required and "C" an optional character. "\" makes
 * the next character a literal and "<", ">" and "|" only change the case. Every other character is a literal: a
 * separator the user may type or leave out. The masks in use are "(000) 000-0000" and "9999999999999999999" (phone)
 * and "00000-9999", "L0L 0L0" and "CCCCCCCCC" (zip).
 */
const REQUIRED = '0LA&';
const OPTIONAL = '9#?aC';
const CASE_SHIFT = '<>|';

interface Slot {
  char: string;
  optional: boolean;
}

/** The placeholders of the mask in order (literals and case shifts left out). */
function slotsOf(mask: string): Slot[] {
  const slots: Slot[] = [];
  for (let i = 0; i < mask.length; i++) {
    const char = mask[i];
    if (char === '\\') {
      i++;
      continue;
    }
    if (REQUIRED.includes(char)) slots.push({ char, optional: false });
    else if (OPTIONAL.includes(char)) slots.push({ char, optional: true });
  }
  return slots;
}

function accepts(placeholder: string, char: string): boolean {
  if ('09#'.includes(placeholder)) return /\d/.test(char);
  if ('L?'.includes(placeholder)) return /[A-Za-z]/.test(char);
  if ('Aa'.includes(placeholder)) return /[A-Za-z0-9]/.test(char);
  return true;
}

/** The letters and digits of a value: separators are skipped when a value is compared with a mask. */
function significant(value: string): string[] {
  return Array.from(value).filter((char) => /[A-Za-z0-9]/.test(char));
}

function isPlaceholder(char: string): boolean {
  return REQUIRED.includes(char) || OPTIONAL.includes(char);
}

/**
 * True when the value fills every required position of the mask, in order, with nothing left over (the legacy
 * MaskCompleted). Optional positions may stay empty. A blank mask or a blank value is accepted: required fields are
 * checked separately.
 */
export function matchesMask(value: string | null | undefined, mask: string | null | undefined): boolean {
  const text = (value ?? '').trim();
  if (!mask?.trim() || !text) return true;
  const slots = slotsOf(mask);
  if (!slots.length) return true;
  const chars = significant(text);
  let position = 0;
  for (const slot of slots) {
    if (position < chars.length && accepts(slot.char, chars[position])) position++;
    else if (!slot.optional) return false;
  }
  return position === chars.length;
}

/** The literal characters of a mask: "00000-9999" gives "-", "(000) 000-0000" gives "() -". */
export function maskLiterals(mask: string | null | undefined): string {
  let literals = '';
  const text = mask ?? '';
  for (let i = 0; i < text.length; i++) {
    const char = text[i];
    if (char === '\\') {
      if (i + 1 < text.length) literals += text[++i];
    } else if (!isPlaceholder(char) && !CASE_SHIFT.includes(char) && !literals.includes(char)) {
      literals += char;
    }
  }
  return literals;
}

/** The value without the literal characters of the mask, as the legacy masked text boxes store it. */
export function removeMaskLiterals(value: string | null | undefined, mask: string | null | undefined): string {
  const literals = maskLiterals(mask);
  return Array.from(value ?? '')
    .filter((char) => !literals.includes(char))
    .join('');
}

/** Shows stored characters in the shape of the mask ("9495551234" with "(000) 000-0000" gives "(949) 555-1234"). */
export function formatToMask(value: string | null | undefined, mask: string | null | undefined): string {
  const text = (value ?? '').trim();
  if (!text || !mask?.trim()) return text;
  const chars = significant(text);
  let position = 0;
  let result = '';
  for (let i = 0; i < mask.length; i++) {
    let char = mask[i];
    let literal = !isPlaceholder(char);
    if (char === '\\' && i + 1 < mask.length) {
      char = mask[++i];
      literal = true;
    }
    if (CASE_SHIFT.includes(char) && !literal) continue;
    if (!literal) {
      if (position >= chars.length) break;
      result += chars[position++];
    } else if (position < chars.length) {
      result += char;
    }
  }
  return position === chars.length ? result.trim() : text;
}

/** The mask with its placeholders replaced by "_", for a placeholder text ("(000) 000-0000" gives "(___) ___-____"). */
export function maskPlaceholder(mask: string | null | undefined): string {
  return Array.from(mask ?? '')
    .filter((char) => !CASE_SHIFT.includes(char) && char !== '\\')
    .map((char) => (isPlaceholder(char) ? '_' : char))
    .join('');
}
