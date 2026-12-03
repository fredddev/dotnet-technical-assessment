export interface JwtPayload {
  sub?: string;
  email?: string;
  name?: string;
  exp?: number;
}

export function decodeJwtPayload(_token: string): JwtPayload | null {
  throw new Error('Not implemented');
}

export function isExpired(_token: string, _now: number = Date.now()): boolean {
  throw new Error('Not implemented');
}
