using System;
namespace OpenMRSLite.Views.Reports
{
 public sealed class ReportPatientEventArgs : EventArgs
 {
  public int PatientId { get; private set; }
  public bool IsLossToFollowUp { get; private set; }
  public ReportPatientEventArgs(int patientId, bool isLossToFollowUp)
  { PatientId = patientId; IsLossToFollowUp = isLossToFollowUp; }
 }
}