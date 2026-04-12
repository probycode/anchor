const STORAGE_KEY = 'anchor-custom-icons';

export function getCustomIcons(): Record<string, string> {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? JSON.parse(raw) : {};
  } catch {
    return {};
  }
}

export function setCustomIcon(imageKey: string, iconUrl: string) {
  if (!imageKey) return;
  const icons = getCustomIcons();
  icons[imageKey] = iconUrl;
  localStorage.setItem(STORAGE_KEY, JSON.stringify(icons));
}

export function removeCustomIcon(imageKey: string) {
  const icons = getCustomIcons();
  delete icons[imageKey];
  localStorage.setItem(STORAGE_KEY, JSON.stringify(icons));
}
