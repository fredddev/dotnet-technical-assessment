import { fakeJwt, inOneHour, oneHourAgo } from '../../../testing/fake-jwt';
import { decodeJwtPayload, isExpired } from './jwt';

describe('jwt', () => {
  it('should decode the payload claims', () => {
    const token = fakeJwt({ email: 'alex@leavemanagement.dev', name: 'Alex Morgan', exp: 123 });

    expect(decodeJwtPayload(token)).toEqual({ email: 'alex@leavemanagement.dev', name: 'Alex Morgan', exp: 123 });
  });

  it('should return null for a malformed token', () => {
    expect(decodeJwtPayload('not-a-jwt')).toBeNull();
  });

  it('should not be expired before exp', () => {
    expect(isExpired(fakeJwt({ exp: inOneHour() }))).toBe(false);
  });

  it('should be expired after exp, without exp, or when malformed', () => {
    expect(isExpired(fakeJwt({ exp: oneHourAgo() }))).toBe(true);
    expect(isExpired(fakeJwt({}))).toBe(true);
    expect(isExpired('not-a-jwt')).toBe(true);
  });
});
