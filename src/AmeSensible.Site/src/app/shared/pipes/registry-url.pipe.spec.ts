import { RegistryUrlPipe } from './registry-url.pipe';

describe('RegistryUrlPipe', () => {
  const pipe = new RegistryUrlPipe();

  it('links a Belgian number to the BCE', () => {
    expect(pipe.transform('0403170701')).toContain('ondernemingsnummer=0403170701');
  });

  it('links a SIREN or a SIRET to the French register', () => {
    const url = 'https://annuaire-entreprises.data.gouv.fr/entreprise/552081317';
    expect(pipe.transform('552081317')).toBe(url);
    expect(pipe.transform('55208131766522')).toBe(url);
  });

  it('does not link a wrong, unknown or missing number', () => {
    expect(pipe.transform('0403170702')).toBeNull();
    expect(pipe.transform('552081318')).toBeNull();
    expect(pipe.transform('W751004076')).toBeNull();
    expect(pipe.transform(null)).toBeNull();
  });
});
