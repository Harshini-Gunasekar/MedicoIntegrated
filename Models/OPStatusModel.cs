using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Dapper.Contrib.Extensions;

namespace medico_backend.Model
{
    public class OpStatusResponse
    {
        public int? op_status_id { get; set; }
        public string? status_key { get; set; }
        public string status_code { get; set; } = string.Empty;
        public string? status_name { get; set; }
        public string default_status_name { get; set; } = string.Empty;
        public string display_status_name { get; set; } = string.Empty;
        public int? display_no { get; set; }
        public bool? is_customized { get; set; }
        public string? tenant_code { get; set; }
        public bool? is_active { get; set; }
        public bool? is_fixed { get; set; }
        public int? sort_order { get; set; }
        public int? usercode { get; set; }
        public DateTime? created_at { get; set; }
        public DateTime? updated_at { get; set; }
    }

    public class OpStatusApiResponse<T>
    {
        public string status { get; set; } = "Success";
        public string message { get; set; } = string.Empty;
        public T? data { get; set; }

        [JsonIgnore]
        public int http_code { get; set; } = 200;

        public static OpStatusApiResponse<T> Success(T data, string message) =>
            new() { status = "Success", message = message, data = data, http_code = 200 };

        public static OpStatusApiResponse<T> Error(int httpCode, string message) =>
            new() { status = "Error", message = message, data = default, http_code = httpCode };
    }

    public class OpStatusSaveRequest
    {
        public int? op_status_id { get; set; }
        public string status_code { get; set; } = string.Empty;
        public string? status_name { get; set; }
        public string display_status_name { get; set; } = string.Empty;
        public int? display_no { get; set; }
        public bool? is_active { get; set; }
        public int? usercode { get; set; }
    }

    public class OpStatusBulkSaveRequest
    {
        public int? usercode { get; set; }
        public List<OpStatusSaveRequest> statuses { get; set; } = new();
    }

    public class OpStatusUpdateRequest
    {
        public int op_status_id { get; set; }
        public string display_status_name { get; set; } = string.Empty;
        public int? display_no { get; set; }
        public int? usercode { get; set; }
    }

    [Table("op_status_master")]
    public class OpStatusMasterModel
    {
        [Dapper.Contrib.Extensions.Key]
        public int op_status_id { get; set; }

        [Required]
        [StringLength(100)]
        public string status_name { get; set; } = string.Empty;

        public string? tenant_code { get; set; }

        public bool is_active { get; set; } = true;

        public bool deleted { get; set; } = false;

        public int? usercode { get; set; }

        public bool is_fixed { get; set; }

        public string? status_key { get; set; }

        public int sort_order { get; set; }

        [Write(false)]
        public int display_no { get; set; }

        [Write(false)]
        public string default_status_name { get; set; } = string.Empty;

        [Write(false)]
        public string display_status_name { get; set; } = string.Empty;

        [Write(false)]
        public bool is_customized { get; set; }

        public DateTime created_at { get; set; }
        public DateTime updated_at { get; set; }
    }
}
