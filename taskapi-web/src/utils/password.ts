// Sunucunun şifre kuralı (PASSWORD_REQUIREMENTS_NOT_MET ile aynı): en az bir harf ve bir rakam.
export const passwordRules = [
  { key: 'passwordRules.letter', test: (value: string) => /\p{L}/u.test(value) },
  { key: 'passwordRules.digit', test: (value: string) => /\d/.test(value) },
] as const

export function meetsPasswordRules(value: string) {
  return passwordRules.every(rule => rule.test(value))
}
