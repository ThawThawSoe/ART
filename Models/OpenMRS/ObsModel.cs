using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OpenMRSLite.Models.OpenMRS
{
    [Table("obs")]
    public class ObsModel : OpenMRSBaseCreate
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int obs_id { get; set; }

        public int person_id { get; set; }
        public PersonModel Person { get; set; }
        public int concept_id { get; set; }

        public int? encounter_id { get; set; }
        public int? order_id { get; set; }
        public DateTime obs_datetime { get; set; }
        public int? location_id { get; set; }
        public int? obs_group_id { get; set; }
        public string accession_number { get; set; }

        public int? value_group_id { get; set; }
        public bool? value_boolean { get; set; }
        public int? value_coded { get; set; }
        public int? value_coded_name_id { get; set; }
        public int? value_drug { get; set; }
        public DateTime? value_datetime { get; set; }
        public Decimal? value_numeric { get; set; }
        public string value_modifier { get; set; }
        public string value_text { get; set; }
        public string value_complex { get; set; }
        public string comments { get; set; }
        public int? previous_version { get; set; }
        public int? visit_id { get; set; }
        public VisitModel Visit { get; set; }
        public DateTime? collection_datetime { get; set; }
        public DateTime? actual_collection_datetime { get; set; }

        public ObsModel()
        {

        }

        public ObsModel(int personId, int conceptId, int encounterId, DateTime obsDt, int locationId, int? visitId)
        {
            this.person_id = personId;
            this.concept_id = conceptId;
            this.encounter_id = encounterId;
            this.obs_datetime = obsDt;
            this.location_id = locationId;
            this.visit_id = visitId;
        }
        public ObsModel(int personId, int conceptId, int encounterId, DateTime obsDt, int locationId,
            int? visitId, int valueCoded) : this(personId, conceptId, encounterId, obsDt, locationId, visitId)
        {
            this.value_coded = valueCoded;
        }
    }
}
