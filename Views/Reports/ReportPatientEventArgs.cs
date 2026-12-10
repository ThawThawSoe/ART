using System;
namespace OpenMRSLite.Views.Reports
{
 public sealed class ReportPatientEventArgs : EventArgs
 {
  public int PatientId { get; private set; }
  public bool IsLossToFollowUp { get; private set; }
  public string ReportName { get; private set; }
  public ReportPatientEventArgs(int patientId, bool isLossToFollowUp)
  { PatientId = patientId; IsLossToFollowUp = isLossToFollowUp; ReportName = isLossToFollowUp ? "LossToFollowUp" : "MissedAppointments"; }
  public ReportPatientEventArgs(int patientId, string reportName)
  { PatientId = patientId; ReportName = reportName; IsLossToFollowUp = reportName == "LossToFollowUp"; }
 }
}
