const configuredApiBase = import.meta.env.VITE_API_BASE_URL?.trim();

export const appConfig = Object.freeze({
  name: 'SkillForge',
  apiBaseUrl: configuredApiBase || '/api',
  requestTimeoutMs: 45000,
  themeStorageKey: 'skillforge_theme',
  sessionTokenKey: 'skillforge_access_token',
  sessionUserKey: 'skillforge_user',
});
