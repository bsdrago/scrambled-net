// Writes the names of the countries in every language of the game, one line for each language.
// They come from Unicode CLDR, which is part of Node. The first line has the codes.
//
// Usage: node ArtSource/make_countries.mjs
import { readdirSync, writeFileSync } from 'node:fs';

const root = new URL('../Assets/ScrambledNet/', import.meta.url);
const languages = readdirSync(new URL('Localization/Game/', root))
  .map(name => /^Game_(.+)\.asset$/.exec(name)?.[1]).filter(Boolean).sort();

// Not countries: groups, tests and the outlying islands without people of their own.
const others = new Set(['EU', 'EZ', 'UN', 'QO', 'XA', 'XB', 'ZZ', 'AC', 'CP', 'CQ', 'DG', 'EA', 'IC', 'TA', 'AQ', 'BV', 'HM', 'IO', 'TF', 'UM', 'GS']);
const letters = [...'ABCDEFGHIJKLMNOPQRSTUVWXYZ'];
const english = new Intl.DisplayNames(['en'], { type: 'region', fallback: 'none' });
const seen = new Set();
const codes = letters.flatMap(a => letters.map(b => a + b)).filter(code => {
  // An old code, such as SU, gives the name of the new one.
  const isCurrent = new Intl.Locale('und', { region: code }).region === code
    && Intl.getCanonicalLocales('und-' + code)[0] === 'und-' + code;
  const name = english.of(code);
  if (!isCurrent || !name || others.has(code) || seen.has(name))
    return false;
  seen.add(name);
  return true;
});

const lines = languages.map(language => {
  // The short names are better, except for these two, which become initials.
  const long = new Intl.DisplayNames([language], { type: 'region' });
  const short = new Intl.DisplayNames([language], { type: 'region', style: 'short' });
  return [language, ...codes.map(code => (code === 'US' || code === 'GB' ? long : short).of(code))].join('\t');
});
writeFileSync(new URL('View/Countries.txt', root), ['', ...codes].join('\t') + '\n' + lines.join('\n') + '\n');
console.log(`${codes.length} countries, ${languages.length} languages`);
