import http from 'k6/http';
import { check, sleep } from 'k6';
import { htmlReport } from "https://raw.githubusercontent.com/benc-uk/k6-reporter/main/dist/bundle.js";
import { textSummary } from "https://jslib.k6.io/k6-summary/0.0.1/index.js";

export const options = {
  stages: [
    { duration: '30s', target: 20 },
    { duration: '1m', target: 20 },
    { duration: '30s', target: 0 },
  ],
  thresholds: {
    http_req_failed: ['rate<0.05'],
  },
};

const baseUrl = `${__ENV.API_URL || 'http://localhost:5034'}/api`;

export function setup() {
  console.log('Seeding 10,000 records...');
  const seedRes = http.post(`${baseUrl}/seed?count=10000`, null, { timeout: '60s' });
  check(seedRes, { 'Db seeded successfully': (r) => r.status === 200 });

  let samplePatientId = 1;
  const getRes = http.get(`${baseUrl}/patients`);
  if (getRes.status === 200) {
    let data = JSON.parse(getRes.body);
    if (data.length > 0) {
      samplePatientId = data[0].id || data[0].Id;
    }
  }

  let sampleDoctorId = 1;
  const docRes = http.get(`${baseUrl}/doctors`);
  if (docRes.status === 200) {
    let data = JSON.parse(docRes.body);
    if (data.length > 0) {
      sampleDoctorId = data[0].id || data[0].Id;
    }
  }

  return { 
    patientId: samplePatientId || 1, 
    doctorId: sampleDoctorId || 1 
  };
}

export default function (data) {
  // 1. GET ALL Patients 
  let resPatients = http.get(`${baseUrl}/patients`);
  check(resPatients, { 'GET patients status 200': (r) => r.status === 200 });

  // 2. GET ALL Doctors
  let resDoctors = http.get(`${baseUrl}/doctors`);
  check(resDoctors, { 'GET doctors status 200': (r) => r.status === 200 });

  // 3. GET Patient records
  let resRecords = http.get(`${baseUrl}/patients/${data.patientId}/records`);
  check(resRecords, { 'GET records status 200/404': (r) => r.status === 200 || r.status === 404 });

  // 4. POST Patient (Stress test inserts)
  const payloadPatient = JSON.stringify({
    firstName: `LoadFirst${Math.random()}`,
    lastName: `LoadLast${Math.random()}`,
    dateOfBirth: new Date(Date.now() - 10000000000).toISOString(),
    bloodType: 'A+'
  });
  let resPostP = http.post(`${baseUrl}/patients`, payloadPatient, { headers: { 'Content-Type': 'application/json' } });
  check(resPostP, { 'POST patient status 201': (r) => r.status === 201 });

  // 6. SEARCH Patients (Load test filter)
  let resSearch = http.get(`${baseUrl}/patients/filter?name=Pat`);
  check(resSearch, { 'SEARCH patients status 200': (r) => r.status === 200 });

  // 7. POST Record
  if (resPostP.status === 201) {
    const newPatient = JSON.parse(resPostP.body);
    const pId = newPatient.id || newPatient.Id;
    const payloadRecord = JSON.stringify({
      patientId: pId,
      doctorId: data.doctorId,
      diagnosis: 'Load Test Diagnosis',
      visitDate: new Date().toISOString()
    });

    let resPostR = http.post(`${baseUrl}/records`, payloadRecord, { headers: { 'Content-Type': 'application/json' } });
    check(resPostR, { 'POST record status 201': (r) => r.status === 201 });
  }

  sleep(1);
}

export function handleSummary(data) {
  return {
    "/scripts/k6-report.html": htmlReport(data),
    stdout: textSummary(data, { indent: " ", enableColors: true }),
  };
}
