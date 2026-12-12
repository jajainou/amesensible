import { RelativeTimePipe } from './relative-time.pipe';

describe('RelativeTimePipe', () => {
  const pipe = new RelativeTimePipe();
  const now = Date.parse('2026-12-10T12:00:00Z');

  it('tells the past and the future in the language of the user', () => {
    expect(pipe.transform('2026-12-10T10:00:00Z', 'fr', now)).toBe('il y a 2 heures');
    expect(pipe.transform('2026-12-12T12:00:00Z', 'en', now)).toBe('in 2 days');
  });

  it('never announces a deadline later than it is', () => {
    expect(pipe.transform('2026-12-13T11:00:00Z', 'fr', now)).toBe('dans 2 jours');
  });
});
