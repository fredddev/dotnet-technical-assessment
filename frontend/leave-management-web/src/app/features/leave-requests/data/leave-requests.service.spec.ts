import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LeaveRequest, LeaveRequestInput } from './leave-request.models';
import { LeaveRequestsService } from './leave-requests.service';

describe('LeaveRequestsService', () => {
  const baseUrl = '/api/leave-requests';
  const leaveRequest: LeaveRequest = {
    id: 'a1',
    type: 'Vacation',
    startDate: '2027-03-01',
    endDate: '2027-03-05',
    reason: 'Trip',
    status: 'Pending',
  };

  let service: LeaveRequestsService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(LeaveRequestsService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should list with the status filter', () => {
    let result: LeaveRequest[] = [];

    service.list('Pending').subscribe((requests) => (result = requests));
    httpMock
      .expectOne((req) => req.method === 'GET' && req.url === baseUrl && req.params.get('status') === 'Pending')
      .flush([leaveRequest]);

    expect(result).toEqual([leaveRequest]);
  });

  it('should list without a status parameter when there is no filter', () => {
    service.list(null).subscribe();

    httpMock.expectOne((req) => req.url === baseUrl && !req.params.has('status')).flush([]);
  });

  it('should get one request by id', () => {
    let result: LeaveRequest | undefined;

    service.getById('a1').subscribe((request) => (result = request));
    httpMock.expectOne({ method: 'GET', url: `${baseUrl}/a1` }).flush(leaveRequest);

    expect(result).toEqual(leaveRequest);
  });

  it('should get the balance', () => {
    let result: unknown;

    service.getBalance().subscribe((balance) => (result = balance));
    httpMock.expectOne({ method: 'GET', url: `${baseUrl}/balance` }).flush({ year: 2027, allowed: 15, used: 5, remaining: 10 });

    expect(result).toEqual({ year: 2027, allowed: 15, used: 5, remaining: 10 });
  });
});
