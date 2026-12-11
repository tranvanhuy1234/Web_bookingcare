# API Doctor & Patient — 26 action mới

Auth không yêu cầu xác minh Email. Public Doctor không cần token, các API khác cần Bearer/session/User hợp lệ và policy tương ứng. /me lấy UserId từ current identity, không nhận Id từ client.

## Doctor: 17 action

| Method | Endpoint | Quyền | Response |
|---|---|---|---|
| GET | /api/doctors | Public | 200 PagedResult<DoctorDto> |
| GET | /api/doctors/{id:int} | Public | 200 DoctorDto |
| GET | /api/doctors/me | DoctorOnly | 200 DoctorProfileDto |
| PATCH | /api/doctors/me/biography | DoctorOnly | 204 |
| GET | /api/admin/doctors | AdminOnly | 200 PagedResult<DoctorProfileDto> |
| GET | /api/admin/doctors/{id:int} | AdminOnly | 200 DoctorProfileDto |
| POST | /api/admin/doctors | AdminOnly | 201 ProfileCreatedResponse + Location |
| POST | /api/admin/doctors/from-user/{userId:int} | AdminOnly | 201 ProfileCreatedResponse |
| PUT | /api/admin/doctors/{id:int} | AdminOnly | 204 |
| PATCH | /api/admin/doctors/{id:int}/activate | AdminOnly | 204 |
| PATCH | /api/admin/doctors/{id:int}/deactivate | AdminOnly | 204 |
| DELETE | /api/admin/doctors/{id:int} | AdminOnly | 204 soft-delete |
| PATCH | /api/admin/doctors/{id:int}/restore | AdminOnly | 204 |
| GET | /api/admin/doctors/{id:int}/specialties | AdminOnly | 200 DoctorSpecialtyDto[] |
| POST | /api/admin/doctors/{id:int}/specialties | AdminOnly | 201 |
| DELETE | /api/admin/doctors/{id:int}/specialties/{specialtyId:int} | AdminOnly | 204 soft revoke |
| PATCH | /api/admin/doctors/{id:int}/specialties/{specialtyId:int}/primary | AdminOnly | 204 |

Public unavailable Doctor trả404 chung. Không trả Email/Phone/token. DoctorProfileDto private dùng chung Admin và self vì cùng bộ dữ liệu hồ sơ, nhưng luôn có guard riêng; public dùng DoctorDto tách biệt.

Query: keyword,specialtyId,minFee,maxFee,minExperience,maxExperience,sortBy(Name/Fee/Experience/CreatedAt),sortDirection(ASC/DESC),pageNumber/pageSize(1/10,max100). Admin thêm isActive/isDeleted; public ignores hai cờ đó và luôn áp dụng eligibility. Tie-break Id cùng chiều.

Create example (dữ liệu giả):
```json
{
  "account":{"fullName":"Bác sĩ thử nghiệm","email":"synthetic@example.invalid","phoneNumber":"0912345678","password":"<password-riêng-15-128-ký-tự>","confirmPassword":"<cùng-password>"},
  "profile":{"qualification":"BS chuyên khoa","experienceYears":10,"biography":"Văn bản thường","consultationFee":200000},
  "specialtyIds":[1,2],
  "primarySpecialtyId":1
}
```
From-user bỏ account, giữ profile/specialtyIds/primarySpecialtyId. PUT admin chỉ nội dung object profile (không bọc profile). PATCH self chỉ {"biography":"Văn bản"}. POST specialty chỉ {"specialtyId":2}.

ProfileCreatedResponse:
```json
{"id":42,"userId":88,"roleAdded":true}
```
Nếu roleAdded=true cho chính User đang dùng, UI clear session và yêu cầu login lại. Không auto-login User mới hoặc thay password User cũ.

DoctorDto: doctorId,fullName,avatarUrl,qualification,experienceYears,biography,consultationFee,specialties[{id,name,slug,isPrimary}],primarySpecialty.
DoctorProfileDto: id,userId,fullName,email,phoneNumber,avatarUrl,qualification,experienceYears,biography,consultationFee,isActive,isDeleted,userIsActive,userIsDeleted,createdAt,updatedAt,deletedAt,specialties.
DoctorSpecialtyDto thêm isActive (link),specialtyIsActive,specialtyIsDeleted cho quản trị.

## Patient: 9 action

| Method | Endpoint | Quyền | Response |
|---|---|---|---|
| GET | /api/admin/patients | AdminOnly | 200 PagedResult<PatientProfileDto> |
| GET | /api/admin/patients/{id:int} | AdminOnly | 200 PatientProfileDto |
| POST | /api/admin/patients | AdminOnly | 201 ProfileCreatedResponse |
| POST | /api/admin/patients/from-user/{userId:int} | AdminOnly | 201 ProfileCreatedResponse |
| PUT | /api/admin/patients/{id:int} | AdminOnly | 204 |
| PATCH | /api/admin/patients/{id:int}/activate | AdminOnly | 204 |
| PATCH | /api/admin/patients/{id:int}/deactivate | AdminOnly | 204 |
| GET | /api/patients/me | PatientOnly | 200 PatientProfileDto |
| PUT | /api/patients/me | PatientOnly | 204 |

Không có Public Patient hoặc DELETE Patient.
Query admin: keyword(Name/Email/Phone),gender0/1/2,minAge,maxAge(0–150),isActive,sortBy(Name/DateOfBirth/CreatedAt),sortDirection,pageNumber,pageSize. Không đưa các hồ sơ về frontend để tính age filter.

Create:
```json
{
  "account":{"fullName":"Bệnh nhân thử nghiệm","email":"patient@example.invalid","phoneNumber":null,"password":"<password-riêng>","confirmPassword":"<cùng-password>"},
  "profile":{"dateOfBirth":"2000-01-01","gender":0,"address":"Hà Nội"}
}
```
From-user/PUT admin/PUT me chỉ object profile, không Account hoặc UserId. Gender/DOB/Address nullable. Họ tên/Email/phone/avatar qua User Management, không API trùng lặp.

PatientProfileDto: id,userId,fullName,email,phoneNumber,avatarUrl,dateOfBirth,gender,address,isActive,userIsActive,userIsDeleted,createdAt,updatedAt,age,profileCompletionPercentage. Age/completion derived, không lưu DB.

## Lỗi và nghiệp vụ

400 Validation: account/password/profile/query sai, duplicate SpecialtyIds, primary không thuộc list, DOB tương lai, fee nhiều hơn2 số lẻ.
401: token/session/User invalid (inactive/deleted/lockout/revoked).
403: role/ownership không phù hợp hoặc PROFILE_INACTIVE khi self profile ngừng hoạt động.
404: DOCTOR_NOT_FOUND/PATIENT_NOT_FOUND/USER_NOT_FOUND hoặc DOCTOR_SPECIALTY_NOT_FOUND.
409: EMAIL_ALREADY_EXISTS/PROFILE_ALREADY_EXISTS/DOCTOR_PROFILE_EXISTS/PATIENT_PROFILE_EXISTS/DOCTOR_DELETED/USER_DELETED.
409: SPECIALTY_UNAVAILABLE/PRIMARY_SPECIALTY_REQUIRED/DOCTOR_USER_INELIGIBLE/PATIENT_USER_INELIGIBLE.
409: DOCTOR_SPECIALTY_EXISTS/LAST_SPECIALTY_PROTECTED/PRIMARY_SPECIALTY_PROTECTED/DOCTOR_SPECIALTY_HAS_APPOINTMENTS.
409: DOCTOR_HAS_PENDING_APPOINTMENTS/DOCTOR_HAS_ACTIVE_SCHEDULES/PATIENT_HAS_PENDING_APPOINTMENTS.
500: lỗi hệ thống an toàn, không raw SQL/stack/hash/token.

Dùng ProblemDetails/ValidationProblemDetails hiện có. Không đổi11 Auth,16 User và12 Specialty action. DateOnly yyyy-MM-dd, audit timestamp UTC. Doctor fee là giá chung hồ sơ, không giá theo chuyên khoa. Không API tạo Schedule/Appointment ở giai đoạn này.

