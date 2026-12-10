import { DistancePipe } from './distance.pipe';

describe('DistancePipe', () => {
  const pipe = new DistancePipe();

  it('formats short distances in meters, rounded to 10 m', () => {
    expect(pipe.transform(347, 'en')).toBe('350 m');
  });

  it('formats long distances in kilometers', () => {
    expect(pipe.transform(1240, 'en')).toBe('1.2 km');
    expect(pipe.transform(1240, 'fr')).toBe('1,2 km');
  });

  it('returns an empty string without distance', () => {
    expect(pipe.transform(null)).toBe('');
  });
});
