namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.VisitRecords;
using Javshani.Common.Models;

public interface IVisitRecordService
{
    Task<PagedResult<VisitRecordListItemDto>> GetListAsync(VisitRecordFilterRequest filter);
    Task<VisitRecordSummaryDto> GetSummaryAsync();
    Task<VisitRecordDetailDto> GetByAppointmentAsync(int appointmentId, int userId, string userName);
    Task<VisitRecordDetailDto> SaveAsync(int appointmentId, SaveVisitRecordRequest request, int userId, string userName);
    Task<VisitRecordDetailDto> MarkSubmittedAsync(int appointmentId, MarkSubmittedRequest request, int userId, string userName);
    Task<VisitRecordDetailDto> MarkExemptAsync(int appointmentId, MarkExemptRequest request, int userId, string userName);
    Task<VisitRecordDetailDto> ReopenAsync(int appointmentId, int userId, string userName);
    Task<PatientIdentityDto> GetPatientAsync(int clientId, int userId, string userName);
    Task<PatientIdentityDto> SavePatientAsync(int clientId, PatientIdentityDto request, int userId, string userName);
    Task<List<DoctorIdentityDto>> GetDoctorsAsync(int userId, string userName);
    Task<DoctorIdentityDto> SaveDoctorAsync(int specialistId, SaveDoctorIdentityRequest request, int userId, string userName);
    Task<PagedResult<VisitRecordAccessLogDto>> GetAccessLogAsync(VisitRecordAccessLogFilterRequest filter);
    Task<List<ServiceCodeDto>> GetServiceCodesAsync();
    Task<ServiceCodeDto> SaveServiceCodeAsync(int serviceId, SaveServiceCodeRequest request);
}
